using UnityEngine.InputSystem;

/// <summary>전투 행동 메뉴용 직접 선택 입력(GP-6). 숫자키 1~9, 패드 십자키 4방향. 리바인드 대상이 아닌 고정 입력이다(Q-GP-11).</summary>
public static partial class GameInput
{
    /// <summary>이번 프레임에 눌린 숫자키(1~9), 없으면 0.</summary>
    public static int BattleDigitDown
    {
        get
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return 0;
            }
            for (int i = 0; i < 9; i++)
            {
                if (kb[Key.Digit1 + i].wasPressedThisFrame)
                {
                    return i + 1;
                }
            }
            return 0;
        }
    }

    /// <summary>이번 프레임에 눌린 십자키 방향(0 위, 1 오른쪽, 2 아래, 3 왼쪽), 없으면 -1.</summary>
    public static int DpadDownDirection
    {
        get
        {
            Gamepad pad = Gamepad.current;
            if (pad == null)
            {
                return -1;
            }
            if (pad.dpad.up.wasPressedThisFrame)
            {
                return 0;
            }
            if (pad.dpad.right.wasPressedThisFrame)
            {
                return 1;
            }
            if (pad.dpad.down.wasPressedThisFrame)
            {
                return 2;
            }
            return pad.dpad.left.wasPressedThisFrame ? 3 : -1;
        }
    }
}
