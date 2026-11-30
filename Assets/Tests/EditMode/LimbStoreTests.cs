using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Save;
using SCoW.Core.State;

namespace SCoW.Tests
{
    /// <summary>LIMB-1 L1: 신체 손상 상태 저장·로드·구세이브 호환(LimbLoss.md 4절·6절·8절). 메모리 내 SaveCodec 만 쓴다(슬롯 파일 미사용).</summary>
    public sealed class LimbStoreTests
    {
        private static GameState RoundTrip(GameState a)
        {
            GameState b;
            Assert.AreEqual(SaveError.None, SaveCodec.TryDecodeState(SaveCodec.EncodeState(a), out b));
            return b;
        }

        private static LimbSet Sample()
        {
            LimbSet set = new LimbSet();
            set.Set(LimbPart.HandR, LimbState.Crippled, 10);
            set.Set(LimbPart.ArmL, LimbState.Crippled, 12);
            set.SetUntreated(LimbPart.ArmL, false);
            set.SetPerm(LimbPart.ArmL, true);
            set.Set(LimbPart.LegR, LimbState.Lost, 6);
            set.SetAid(LimbPart.LegR, LimbAid.Peg);
            set.Set(LimbPart.EyeL, LimbState.Hurt, 20);
            set.SetAid(LimbPart.EyeL, LimbAid.Patch);
            set.Set(LimbPart.Tongue, LimbState.Hurt, 21);
            set.HasCrutch = true;
            set.HasWheelchair = true;
            return set;
        }

        private static void AssertSame(LimbSet e, LimbSet a)
        {
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                LimbPart p = (LimbPart)i;
                Assert.AreEqual(e.Get(p), a.Get(p), "state " + p);
                Assert.AreEqual(e.SinceTime(p), a.SinceTime(p), "since " + p);
                Assert.AreEqual(e.IsPerm(p), a.IsPerm(p), "perm " + p);
                Assert.AreEqual(e.IsUntreated(p), a.IsUntreated(p), "untreated " + p);
                Assert.AreEqual(e.AidOf(p), a.AidOf(p), "aid " + p);
            }
            Assert.AreEqual(e.HasCrutch, a.HasCrutch);
            Assert.AreEqual(e.HasWheelchair, a.HasWheelchair);
        }

        private static void AssertAllSound(LimbSet a)
        {
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                LimbPart p = (LimbPart)i;
                Assert.AreEqual(LimbState.Sound, a.Get(p), p.ToString());
                Assert.IsFalse(a.IsPerm(p));
                Assert.IsFalse(a.IsUntreated(p));
                Assert.AreEqual(LimbAid.None, a.AidOf(p));
            }
            Assert.IsFalse(a.HasCrutch);
            Assert.IsFalse(a.HasWheelchair);
        }

        [Test]
        public void OldState_NoLimbKeys_OpensAsOffAndAllSound()
        {
            GameState s = GameState.New();
            Assert.AreEqual(LimbMode.Off, LimbStore.GetMode(s));
            AssertAllSound(LimbStore.Load(s));
            AssertAllSound(LimbStore.LoadParty(s, "albert"));
        }

        [Test]
        public void SaveLoad_RoundTripThroughCodec_Identical()
        {
            GameState s = GameState.New();
            LimbStore.SetMode(s, LimbMode.Mild);
            LimbStore.Save(s, Sample());
            GameState back = RoundTrip(s);
            Assert.IsTrue(s.Equals(back));
            Assert.AreEqual(LimbMode.Mild, LimbStore.GetMode(back));
            AssertSame(Sample(), LimbStore.Load(back));
        }

        [Test]
        public void Save_AllSound_WritesNothingAndClearsOldKeys()
        {
            GameState fresh = GameState.New();
            GameState s = GameState.New();
            LimbStore.Save(s, Sample());
            Assert.IsFalse(s.Equals(fresh));
            LimbStore.Save(s, new LimbSet());
            Assert.IsTrue(s.Equals(fresh));
        }

        [Test]
        public void Save_DoesNotTouchOtherKeys()
        {
            GameState s = GameState.New();
            s.SetFlag("custom.flag", true);
            s.SetCounter("custom.count", 7);
            s.SetText("custom.text", "x");
            GameState before = s.Clone();
            LimbStore.Save(s, new LimbSet());
            Assert.IsTrue(before.Equals(s));
            LimbStore.Save(s, Sample());
            Assert.IsTrue(s.GetFlag("custom.flag"));
            Assert.AreEqual(7, s.GetCounter("custom.count"));
            Assert.AreEqual("x", s.GetText("custom.text"));
        }

        [Test]
        public void Load_ArmLostOnly_CascadesHandLost()
        {
            GameState s = GameState.New();
            s.SetCounter(LimbKeys.Part(LimbPart.ArmR), (int)LimbState.Lost);
            s.SetCounter(LimbKeys.Since(LimbPart.ArmR), 9);
            LimbSet set = LimbStore.Load(RoundTrip(s));
            Assert.AreEqual(LimbState.Lost, set.Get(LimbPart.ArmR));
            Assert.AreEqual(LimbState.Lost, set.Get(LimbPart.HandR));
            Assert.AreEqual(LimbState.Sound, set.Get(LimbPart.HandL));
            Assert.AreEqual(9, set.SinceTime(LimbPart.HandR));
            Assert.IsFalse(set.IsPerm(LimbPart.HandR));
        }

        [Test]
        public void Load_ArmLostAndHandHurt_HandBecomesLost()
        {
            GameState s = GameState.New();
            s.SetCounter(LimbKeys.Part(LimbPart.HandL), (int)LimbState.Hurt);
            s.SetCounter(LimbKeys.Part(LimbPart.ArmL), (int)LimbState.Lost);
            Assert.AreEqual(LimbState.Lost, LimbStore.Load(s).Get(LimbPart.HandL));
        }

        [Test]
        public void Load_KeyOrderIrrelevant()
        {
            GameState a = new GameState();
            GameState b = new GameState();
            string[] keys = { "limb.armr", "limb.handr", "limb.legl", "limb.eyer", "limb.eyel" };
            int[] vals = { 3, 1, 2, 3, 3 };
            for (int i = 0; i < keys.Length; i++)
            {
                a.SetCounter(keys[i], vals[i]);
            }
            for (int i = keys.Length - 1; i >= 0; i--)
            {
                b.SetCounter(keys[i], vals[i]);
            }
            AssertSame(LimbStore.Load(a), LimbStore.Load(b));
            Assert.AreEqual(SaveCodec.EncodeState(a), SaveCodec.EncodeState(b));
        }

        [Test]
        public void Load_ShuffledTextLines_SameResult()
        {
            GameState s = GameState.New();
            LimbStore.SetMode(s, LimbMode.Standard);
            LimbStore.Save(s, Sample());
            string[] lines = SaveCodec.EncodeState(s).Split('\n');
            List<string> body = new List<string>();
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length > 0 && !lines[i].StartsWith("END "))
                {
                    body.Add(lines[i]);
                }
            }
            body.Reverse();
            string text = lines[0] + "\n" + string.Join("\n", body) + "\nEND " + body.Count + "\n";
            GameState back;
            Assert.AreEqual(SaveError.None, SaveCodec.TryDecodeState(text, out back));
            Assert.IsTrue(s.Equals(back));
            AssertSame(Sample(), LimbStore.Load(back));
        }

        [Test]
        public void Load_SaneClamp_TongueEyesAndInvalid()
        {
            GameState s = new GameState();
            s.SetCounter("limb.tongue", 2);
            s.SetCounter("limb.eyer", 3);
            s.SetCounter("limb.eyel", 3);
            s.SetCounter("limb.legr", 9);
            s.SetCounter("limb.legl", -4);
            LimbSet set = LimbStore.Load(s);
            Assert.AreEqual(LimbState.Hurt, set.Get(LimbPart.Tongue));
            Assert.AreEqual(LimbState.Lost, set.Get(LimbPart.EyeR));
            Assert.AreEqual(LimbState.Crippled, set.Get(LimbPart.EyeL));
            Assert.AreEqual(LimbState.Sound, set.Get(LimbPart.LegR));
            Assert.AreEqual(LimbState.Sound, set.Get(LimbPart.LegL));
        }

        [Test]
        public void Load_PermUntreatedOnSound_Ignored()
        {
            GameState s = new GameState();
            s.SetFlag("limb.handr.perm", true);
            s.SetFlag("limb.handr.untreated", true);
            s.SetCounter("limb.handr.since", 5);
            LimbSet set = LimbStore.Load(s);
            Assert.IsFalse(set.IsPerm(LimbPart.HandR));
            Assert.IsFalse(set.IsUntreated(LimbPart.HandR));
        }

        [Test]
        public void Mode_InvalidValueReadsOff_ValidRoundTrips()
        {
            GameState s = new GameState();
            s.SetCounter(LimbKeys.Mode, 7);
            Assert.AreEqual(LimbMode.Off, LimbStore.GetMode(s));
            LimbStore.SetMode(s, LimbMode.Standard);
            Assert.AreEqual(LimbMode.Standard, LimbStore.GetMode(RoundTrip(s)));
            LimbStore.SetMode(s, LimbMode.Off);
            Assert.IsFalse(s.Counters.ContainsKey(LimbKeys.Mode));
        }

        [Test]
        public void Aid_UnknownId_ReadsNone()
        {
            GameState s = new GameState();
            s.SetCounter("limb.legr", 3);
            s.SetText("limb.aid.legr", "laser");
            Assert.AreEqual(LimbAid.None, LimbStore.Load(s).AidOf(LimbPart.LegR));
        }

        [Test]
        public void Party_RoundTrip_OnlyHandArmLeg_LostBecomesCrippled()
        {
            GameState s = GameState.New();
            LimbSet set = new LimbSet();
            set.IsParty = true;
            set.Set(LimbPart.HandL, LimbState.Hurt, 0);
            set.Set(LimbPart.LegR, LimbState.Crippled, 0);
            set.Set(LimbPart.EyeR, LimbState.Hurt, 0);
            LimbStore.SaveParty(s, "albert", set);
            Assert.AreEqual(2, s.GetCounter("party.albert.limb.legr"));
            Assert.AreEqual(1, s.GetCounter("party.albert.limb.handl"));
            Assert.IsFalse(s.Counters.ContainsKey("party.albert.limb.eyer"));
            LimbSet back = LimbStore.LoadParty(RoundTrip(s), "albert");
            Assert.IsTrue(back.IsParty);
            Assert.AreEqual(LimbState.Hurt, back.Get(LimbPart.HandL));
            Assert.AreEqual(LimbState.Crippled, back.Get(LimbPart.LegR));
            Assert.AreEqual(LimbState.Sound, back.Get(LimbPart.EyeR));
            AssertAllSound(LimbStore.LoadParty(s, "maeve"));
            s.SetCounter("party.maeve.limb.legl", 3);
            Assert.AreEqual(LimbState.Crippled, LimbStore.LoadParty(s, "maeve").Get(LimbPart.LegL));
        }

        [Test]
        public void SlotMeta_UnchangedByLimbKeys()
        {
            SaveMeta meta = new SaveMeta();
            meta.SchemaVersion = GameState.CurrentSchemaVersion;
            meta.SavedAtUtcTicks = 637000000000000000L;
            meta.PlayTimeSec = 321;
            meta.PlaceId = "Hospital";
            meta.TimeCount = 9;
            GameState plain = GameState.New();
            GameState withLimb = GameState.New();
            LimbStore.SetMode(withLimb, LimbMode.Standard);
            LimbStore.Save(withLimb, Sample());
            SaveMeta a;
            SaveMeta b;
            GameState sa;
            GameState sb;
            Assert.AreEqual(SaveError.None, SaveCodec.TryDecodeSlot(SaveCodec.EncodeSlot(meta, plain), out a, out sa));
            Assert.AreEqual(SaveError.None, SaveCodec.TryDecodeSlot(SaveCodec.EncodeSlot(meta, withLimb), out b, out sb));
            Assert.AreEqual(SaveCodec.EncodeMeta(meta), SaveCodec.EncodeMeta(a));
            Assert.AreEqual(SaveCodec.EncodeMeta(a), SaveCodec.EncodeMeta(b));
            Assert.IsTrue(withLimb.Equals(sb));
        }

        [Test]
        public void Keys_NamesFixed()
        {
            Assert.AreEqual("limb.handr", LimbKeys.Part(LimbPart.HandR));
            Assert.AreEqual("limb.tongue.since", LimbKeys.Since(LimbPart.Tongue));
            Assert.AreEqual("limb.legl.perm", LimbKeys.Perm(LimbPart.LegL));
            Assert.AreEqual("limb.armr.untreated", LimbKeys.Untreated(LimbPart.ArmR));
            Assert.AreEqual("limb.aid.eyel", LimbKeys.Aid(LimbPart.EyeL));
            Assert.AreEqual("limb.seen.eyer", LimbKeys.Seen(LimbPart.EyeR));
            Assert.AreEqual("party.albert.limb.legr", LimbKeys.Party("albert", LimbPart.LegR));
            Assert.AreEqual("limb.mode", LimbKeys.Mode);
            Assert.AreEqual("limb.item.crutch", LimbKeys.ItemCrutch);
            Assert.AreEqual("limb.item.wheelchair", LimbKeys.ItemWheelchair);
        }
    }
}
