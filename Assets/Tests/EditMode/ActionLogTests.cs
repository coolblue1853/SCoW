using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Save;
using SCoW.Core.State;
using SCoW.Core.World;

namespace SCoW.Tests
{
    /// <summary>GP-4: 행동 기록(ActionLog) - 추가·상한·일차 필터·직렬화·구세이브·실패 전진 표지·글 만들기.</summary>
    public sealed class ActionLogTests
    {
        private static GameState AtTime(int time)
        {
            GameState s = GameState.New();
            s.SetCounter("timeCount", time);
            return s;
        }

        private static LogEntry Check(string label, int roll, int target, SuccessLevel level)
        {
            LogEntry e = new LogEntry();
            e.Kind = LogKind.Check;
            e.Label = label;
            e.Skill = "Persuasion";
            e.Roll = roll;
            e.Target = target;
            e.Level = (int)level;
            return e;
        }

        private static GameState RoundTrip(GameState s)
        {
            GameState copy;
            Assert.AreEqual(SaveError.None, SaveCodec.TryDecodeState(SaveCodec.EncodeState(s), out copy));
            return copy;
        }

        [Test]
        public void NewState_HasEmptyLog()
        {
            Assert.AreEqual(0, ActionLog.Load(GameState.New()).Count);
            Assert.IsNull(ActionLog.LastCheck(GameState.New()));
        }

        [Test]
        public void AddCheck_StampsDayAndSlotFromTimeCount()
        {
            GameState s = AtTime(6);
            ActionLog.Add(s, Check("Warden : Persuade", 34, 60, SuccessLevel.Success));
            LogEntry e = ActionLog.Load(s)[0];
            Assert.AreEqual(WorldClock.Day(6), e.Day);
            Assert.AreEqual(WorldClock.SlotInDay(6), e.Slot);
            Assert.AreEqual(34, e.Roll);
            Assert.AreEqual(60, e.Target);
            Assert.AreEqual("Warden : Persuade", e.Label);
        }

        [Test]
        public void Add_KeepsOrderAndCapsAtMax()
        {
            GameState s = AtTime(1);
            for (int i = 0; i < ActionLog.MaxEntries + 5; i++)
            {
                ActionLog.Add(s, Check("c" + i, i, 50, SuccessLevel.Failure));
            }
            List<LogEntry> all = ActionLog.Load(s);
            Assert.AreEqual(ActionLog.MaxEntries, all.Count);
            Assert.AreEqual("c5", all[0].Label);
            Assert.AreEqual("c" + (ActionLog.MaxEntries + 4), all[all.Count - 1].Label);
        }

        [Test]
        public void RoundTrip_PreservesEveryFieldAndEscapes()
        {
            GameState s = AtTime(10);
            LogEntry e = Check("a|b\nc\\d", 99, 40, SuccessLevel.Fumble);
            e.Pushed = true;
            e.LuckSpent = 7;
            e.FailForward = true;
            e.Note = "x|y";
            ActionLog.Add(s, e);
            GameState copy = RoundTrip(s);
            LogEntry r = ActionLog.Load(copy)[0];
            Assert.AreEqual("a|b\nc\\d", r.Label);
            Assert.AreEqual("x|y", r.Note);
            Assert.IsTrue(r.Pushed);
            Assert.IsTrue(r.FailForward);
            Assert.AreEqual(7, r.LuckSpent);
            Assert.AreEqual((int)SuccessLevel.Fumble, r.Level);
            Assert.AreEqual(ActionLog.Load(s)[0].Day, r.Day);
        }

        [Test]
        public void OldSave_WithoutLogKey_LoadsEmpty()
        {
            GameState s = GameState.New();
            s.Texts.Remove(ActionLog.Key);
            GameState copy = RoundTrip(s);
            Assert.AreEqual(0, ActionLog.Load(copy).Count);
        }

        [Test]
        public void Load_IgnoresBrokenLines()
        {
            GameState s = GameState.New();
            s.SetText(ActionLog.Key, "garbage\n1|2\n");
            Assert.AreEqual(0, ActionLog.Load(s).Count);
        }

        [Test]
        public void ForDay_FiltersByDay()
        {
            GameState s = AtTime(1);
            ActionLog.Add(s, Check("d1", 1, 50, SuccessLevel.Success));
            s.SetCounter("timeCount", 5);
            ActionLog.Add(s, Check("d2", 1, 50, SuccessLevel.Success));
            List<LogEntry> d2 = ActionLog.ForDay(ActionLog.Load(s), WorldClock.Day(5));
            Assert.AreEqual(1, d2.Count);
            Assert.AreEqual("d2", d2[0].Label);
        }

        [Test]
        public void MarkLastFailForward_FlagsNewestMatchingCheck()
        {
            GameState s = AtTime(1);
            ActionLog.Add(s, Check("DeadBody : Look", 90, 40, SuccessLevel.Failure));
            ActionLog.MarkLastFailForward(s, "Other");
            Assert.IsFalse(ActionLog.Load(s)[0].FailForward);
            ActionLog.MarkLastFailForward(s, "DeadBody : Look");
            Assert.IsTrue(ActionLog.Load(s)[0].FailForward);
            Assert.AreEqual(1, ActionLog.Load(s).Count);
        }

        [Test]
        public void ClueMarker_StaysDoneAfterLogTrimmedPast60()
        {
            GameState s = AtTime(1);
            Assert.IsTrue(ClueMarkers.IsPending(s, "Sewer"));
            ActionLog.Add(s, Check("Sewer : Picking", 90, 40, SuccessLevel.Failure));
            Assert.IsFalse(ClueMarkers.IsPending(s, "Sewer"));
            for (int i = 0; i < ActionLog.MaxEntries + 5; i++)
            {
                ActionLog.Add(s, Check("c" + i, i, 50, SuccessLevel.Failure));
            }
            Assert.AreEqual(ActionLog.MaxEntries, ActionLog.Load(s).Count);
            Assert.IsFalse(ClueMarkers.IsPending(s, "Sewer"));
        }

        [Test]
        public void AddChoice_RecordsNonCheckEntry()
        {
            GameState s = AtTime(8);
            ActionLog.AddChoice(s, "party.join", "albert");
            LogEntry e = ActionLog.Load(s)[0];
            Assert.AreEqual(LogKind.Choice, e.Kind);
            Assert.AreEqual("party.join", e.Label);
            Assert.AreEqual("albert", e.Note);
            Assert.IsNull(ActionLog.LastCheck(s));
        }

        [Test]
        public void LastCheck_ReturnsNewestCheck()
        {
            GameState s = AtTime(1);
            ActionLog.Add(s, Check("one", 1, 50, SuccessLevel.Success));
            ActionLog.Add(s, Check("two", 99, 50, SuccessLevel.Fumble));
            ActionLog.AddChoice(s, "party.join", "maeve");
            Assert.AreEqual("two", ActionLog.LastCheck(s).Label);
        }

        [Test]
        public void Line_ShowsRollTargetResultAndTags()
        {
            LogEntry e = Check("Warden : Persuade", 34, 60, SuccessLevel.Success);
            e.Pushed = true;
            e.LuckSpent = 3;
            string ko = ActionLog.Line(e, true);
            Assert.That(ko, Does.Contain("34"));
            Assert.That(ko, Does.Contain("60"));
            Assert.That(ko, Does.Contain("성공"));
            Assert.That(ko, Does.Contain("밀어붙"));
            Assert.That(ko, Does.Contain("행운"));
            string en = ActionLog.Line(e, false);
            Assert.That(en, Does.Contain("Success"));
            Assert.That(en, Does.Contain("Push"));
        }

        [Test]
        public void Line_FailForward_ShowsClueTag()
        {
            LogEntry e = Check("DeadBody : Look", 90, 40, SuccessLevel.Failure);
            e.FailForward = true;
            Assert.That(ActionLog.Line(e, true), Does.Contain("전진"));
        }

        [Test]
        public void Line_ChoiceKnownAndUnknownLabel()
        {
            LogEntry join = new LogEntry { Kind = LogKind.Choice, Label = "party.join", Note = "albert" };
            Assert.That(ActionLog.Line(join, true), Does.Contain("합류"));
            LogEntry other = new LogEntry { Kind = LogKind.Choice, Label = "weird.key", Note = "zz" };
            Assert.That(ActionLog.Line(other, true), Does.Contain("weird.key"));
        }

        [Test]
        public void DeathSummary_NamesCauseAndLastCheck()
        {
            GameState s = AtTime(3);
            ActionLog.Add(s, Check("Sewer : Look", 88, 40, SuccessLevel.Failure));
            string hp = ActionLog.DeathSummary(s, DeathCause.Hp, true);
            Assert.That(hp, Does.Contain("HP"));
            Assert.That(hp, Does.Contain("Sewer : Look"));
            Assert.That(ActionLog.DeathSummary(s, DeathCause.Sanity, true), Does.Contain("SAN"));
            string none = ActionLog.DeathSummary(GameState.New(), DeathCause.Hp, true);
            Assert.That(none, Does.Not.Contain("Sewer"));
        }

        [Test]
        public void PartyJoin_WritesChoiceLog()
        {
            GameState s = AtTime(8);
            PartyState.Join(s, CompanionDefs.Albert);
            List<LogEntry> all = ActionLog.Load(s);
            Assert.AreEqual(1, all.Count);
            Assert.AreEqual("party.join", all[0].Label);
        }

        [Test]
        public void ClueMarkers_PendingUntilAllCoreChecksLogged()
        {
            GameState s = AtTime(5);
            Assert.IsTrue(ClueMarkers.IsPending(s, "DeadBody"));
            ActionLog.Add(s, Check("DeadBody : Diagnosis", 10, 50, SuccessLevel.Success));
            Assert.IsTrue(ClueMarkers.IsPending(s, "DeadBody")); // Look 이 남았다
            ActionLog.Add(s, Check("DeadBody : Look", 90, 50, SuccessLevel.Failure)); // 핵심은 실패해도 전진한다
            Assert.IsFalse(ClueMarkers.IsPending(s, "DeadBody"));
        }

        [Test]
        public void ClueMarkers_NonClueObjectOrNullState_NotPending()
        {
            Assert.IsFalse(ClueMarkers.IsPending(GameState.New(), "Chair"));
            Assert.IsFalse(ClueMarkers.IsPending(null, "Sewer"));
            Assert.IsFalse(ClueMarkers.IsPending(GameState.New(), null));
        }

        [Test]
        public void ClueMarkers_ChoiceEntryDoesNotCountAsCheck()
        {
            GameState s = AtTime(5);
            ActionLog.AddChoice(s, "Sewer : Picking", "x");
            Assert.IsTrue(ClueMarkers.IsPending(s, "Sewer"));
        }
    }
}
