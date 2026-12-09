using NUnit.Framework;
using SCoW.Core.Ui;

namespace SCoW.Tests
{
    /// <summary>수첩 북마크 키·패드 커서(패드 점검에서 키로 항목을 열 수 없던 것).</summary>
    public class BookmarkCursorTests
    {
        [Test]
        public void MovesInsideList()
        {
            int pass;
            Assert.AreEqual(1, BookmarkCursor.Apply(0, 3, 1, out pass));
            Assert.AreEqual(0, pass);
            Assert.AreEqual(0, BookmarkCursor.Apply(1, 3, -1, out pass));
            Assert.AreEqual(0, pass);
        }

        [Test]
        public void PassesPageStepAtEnds()
        {
            int pass;
            Assert.AreEqual(0, BookmarkCursor.Apply(2, 3, 1, out pass));
            Assert.AreEqual(1, pass);
            int c = BookmarkCursor.Apply(0, 3, -1, out pass);
            Assert.AreEqual(-1, pass);
            Assert.AreEqual(2, BookmarkCursor.Clamp(c, 3));
        }

        [Test]
        public void EmptyListPassesStepThrough()
        {
            int pass;
            Assert.AreEqual(-1, BookmarkCursor.Apply(0, 0, 1, out pass));
            Assert.AreEqual(1, pass);
        }

        [Test]
        public void NoStepKeepsAndClampsCursor()
        {
            int pass;
            Assert.AreEqual(2, BookmarkCursor.Apply(5, 3, 0, out pass));
            Assert.AreEqual(0, BookmarkCursor.Apply(-1, 3, 0, out pass));
            Assert.AreEqual(0, pass);
        }
    }
}
