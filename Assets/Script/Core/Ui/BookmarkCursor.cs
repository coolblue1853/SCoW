namespace SCoW.Core.Ui
{
    /// <summary>
    /// 수첩 북마크(인물·사건·장소 목록) 키보드·패드 커서 규칙. 마우스는 북마크를 바로 눌렀지만 키·패드는 열 방법이 없었다.
    /// 위/아래로 한 칸씩 움직이다가 보이는 목록 끝을 넘으면 기존 쪽 넘김(6개씩)으로 넘기고, 새 쪽의 첫(끝) 칸에 커서를 둔다.
    /// </summary>
    public static class BookmarkCursor
    {
        /// <summary>커서를 0..count-1 로 맞춘다. 칸이 없으면 -1. 음수는 첫 칸, 큰 값(int.MaxValue)은 끝 칸.</summary>
        public static int Clamp(int cursor, int count)
        {
            if (count <= 0)
            {
                return -1;
            }
            if (cursor < 0)
            {
                return 0;
            }
            return cursor >= count ? count - 1 : cursor;
        }

        /// <summary>
        /// step(-1/0/+1)을 적용한다. 목록 안에서 움직이면 passStep=0, 끝을 넘으면 passStep=step(쪽 넘김에 맡김)이고
        /// 커서는 새 쪽의 첫 칸(아래로) 또는 끝 칸(위로, int.MaxValue)을 가리킨다. 칸이 없으면 step 을 그대로 넘긴다.
        /// </summary>
        public static int Apply(int cursor, int count, int step, out int passStep)
        {
            passStep = 0;
            if (count <= 0)
            {
                passStep = step;
                return -1;
            }
            int c = Clamp(cursor, count);
            if (step == 0)
            {
                return c;
            }
            int n = c + step;
            if (n >= 0 && n < count)
            {
                return n;
            }
            passStep = step;
            return step > 0 ? 0 : int.MaxValue;
        }
    }
}
