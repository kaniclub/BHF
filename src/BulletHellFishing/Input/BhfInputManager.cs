// ----------------------------
// ミニゲーム中の入力を収集し、移動・ジャンプ・バリア・諦める操作として判定する。
// ----------------------------
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework;
using StardewModdingAPI.Utilities;

namespace BulletHellFishing.Input;

internal sealed class BhfInputManager
{
    private const float LeftStickDeadZone = 0.25f;

    private readonly KeybindList? jumpKeybind;
    private readonly KeybindList? barrierKeybind;
    private readonly KeybindList? giveUpKeybind;
    private KeyboardState previousKeyboardState;
    private KeyboardState currentKeyboardState;
    private GamePadState previousGamePadState;
    private GamePadState currentGamePadState;

    public BhfInputSnapshot CurrentSnapshot { get; private set; }

    // ----------------------------
    // 設定済みキーを読み込み、ミニゲーム入力を管理する状態を初期化する。
    // ----------------------------
    public BhfInputManager(ModConfig config)
    {
        this.jumpKeybind = config.JumpKey;
        this.barrierKeybind = config.BarrierKey;
        this.giveUpKeybind = config.GiveUpKey;
    }

    // ----------------------------
    // 現在の状態を更新する。
    // ----------------------------
    public void Update()
    {
        this.previousKeyboardState = this.currentKeyboardState;
        this.previousGamePadState = this.currentGamePadState;

        this.currentKeyboardState = Keyboard.GetState();
        this.currentGamePadState = GamePad.GetState(PlayerIndex.One);
        this.CurrentSnapshot = this.BuildSnapshot();
    }

    // ----------------------------
    // 予約済みのシステムキーかどうかを判定する。
    // ----------------------------
    public bool IsReservedKey(Keys key)
    {
        return key is Keys.A or Keys.D or Keys.Left or Keys.Right or Keys.Enter
            || BhfInputBindingParser.ContainsKey(this.jumpKeybind, key)
            || BhfInputBindingParser.ContainsKey(this.barrierKeybind, key)
            || BhfInputBindingParser.ContainsKey(this.giveUpKeybind, key);
    }

    // ----------------------------
    // 予約済みのシステムボタンかどうかを判定する。
    // ----------------------------
    public bool IsReservedButton(Buttons button)
    {
        return button is Buttons.A or Buttons.Start or Buttons.DPadLeft or Buttons.DPadRight
            || BhfInputBindingParser.ContainsButton(this.jumpKeybind, button)
            || BhfInputBindingParser.ContainsButton(this.barrierKeybind, button)
            || BhfInputBindingParser.ContainsButton(this.giveUpKeybind, button);
    }

    // ----------------------------
    // 必要なデータを組み立てる。
    // ----------------------------
    private BhfInputSnapshot BuildSnapshot()
    {
        bool keyboardLeft = this.currentKeyboardState.IsKeyDown(Keys.A) || this.currentKeyboardState.IsKeyDown(Keys.Left);
        bool keyboardRight = this.currentKeyboardState.IsKeyDown(Keys.D) || this.currentKeyboardState.IsKeyDown(Keys.Right);
        bool dpadLeft = this.currentGamePadState.IsButtonDown(Buttons.DPadLeft);
        bool dpadRight = this.currentGamePadState.IsButtonDown(Buttons.DPadRight);

        float rawStickX = this.currentGamePadState.IsConnected ? this.currentGamePadState.ThumbSticks.Left.X : 0f;
        float normalizedStickX = MathF.Abs(rawStickX) >= LeftStickDeadZone
            ? MathHelper.Clamp(rawStickX, -1f, 1f)
            : 0f;

        float horizontalAxis = 0f;
        if (keyboardLeft || dpadLeft)
            horizontalAxis -= 1f;
        if (keyboardRight || dpadRight)
            horizontalAxis += 1f;

        if (MathF.Abs(normalizedStickX) > MathF.Abs(horizontalAxis))
            horizontalAxis = normalizedStickX;

        horizontalAxis = MathHelper.Clamp(horizontalAxis, -1f, 1f);

        BhfHorizontalIntent intent = horizontalAxis switch
        {
            <= -LeftStickDeadZone => BhfHorizontalIntent.Left,
            >= LeftStickDeadZone => BhfHorizontalIntent.Right,
            _ => BhfHorizontalIntent.None,
        };

        bool jumpHeld = this.IsKeybindDown(this.jumpKeybind);
        bool jumpPressed = this.IsKeybindPressed(this.jumpKeybind);
        bool barrierPressed = this.IsKeybindPressed(this.barrierKeybind);
        bool confirmPressed = this.WasKeyPressed(Keys.Enter) || this.WasButtonPressed(Buttons.A) || this.WasButtonPressed(Buttons.Start);
        bool cancelPressed = this.IsKeybindPressed(this.giveUpKeybind);

        return new BhfInputSnapshot(
            horizontalAxis: horizontalAxis,
            rawStickX: rawStickX,
            horizontalIntent: intent,
            moveLeftHeld: intent == BhfHorizontalIntent.Left,
            moveRightHeld: intent == BhfHorizontalIntent.Right,
            jumpPressed: jumpPressed,
            jumpHeld: jumpHeld,
            barrierPressed: barrierPressed,
            confirmPressed: confirmPressed,
            cancelPressed: cancelPressed);
    }

    // ----------------------------
    // 指定キーがこのフレームで押されたかを判定する。
    // ----------------------------
    private bool WasKeyPressed(Keys key)
    {
        return this.currentKeyboardState.IsKeyDown(key) && !this.previousKeyboardState.IsKeyDown(key);
    }

    // ----------------------------
    // ボタン押されたかどうかを判定する。
    // ----------------------------
    private bool WasButtonPressed(Buttons button)
    {
        return this.currentGamePadState.IsButtonDown(button) && !this.previousGamePadState.IsButtonDown(button);
    }

    // ----------------------------
    // ジャンプの表示名を取得する。
    // ----------------------------
    public string GetJumpBindingDisplay(string unassignedLabel)
    {
        return BhfInputBindingParser.FormatKeybindList(this.jumpKeybind, unassignedLabel);
    }

    // ----------------------------
    // バリアの表示名を取得する。
    // ----------------------------
    public string GetBarrierBindingDisplay(string mouseLabel, string unassignedLabel)
    {
        string bindingText = BhfInputBindingParser.FormatKeybindList(this.barrierKeybind, unassignedLabel);
        if (!BhfInputBindingParser.ContainsMouseLeft(this.barrierKeybind))
            return bindingText;

        List<string> parts = new() { mouseLabel };
        if (!string.Equals(bindingText, unassignedLabel, System.StringComparison.Ordinal))
            parts.Add(bindingText);

        return string.Join(" / ", parts.Distinct(System.StringComparer.OrdinalIgnoreCase));
    }

    // ----------------------------
    // 諦める操作の表示名を取得する。
    // ----------------------------
    public string GetGiveUpBindingDisplay(string unassignedLabel)
    {
        return BhfInputBindingParser.FormatKeybindList(this.giveUpKeybind, unassignedLabel);
    }

    // ----------------------------
    // 指定キーが諦める操作に含まれるかを判定する。
    // ----------------------------
    public bool IsGiveUpKey(Keys key)
    {
        return BhfInputBindingParser.ContainsKey(this.giveUpKeybind, key);
    }

    // ----------------------------
    // 指定ボタンが諦める操作に含まれるかを判定する。
    // ----------------------------
    public bool IsGiveUpButton(Buttons button)
    {
        return BhfInputBindingParser.ContainsButton(this.giveUpKeybind, button);
    }

    // ----------------------------
    // 現在の状態で実行できるかを判定する。
    // ----------------------------
    public bool CanTriggerBarrierWithLeftClick()
    {
        return BhfInputBindingParser.ContainsMouseLeft(this.barrierKeybind);
    }

    // ----------------------------
    // 指定したキー設定のいずれかが押下中かを判定する。
    // ----------------------------
    private bool IsKeybindDown(KeybindList? keybind)
    {
        if (keybind is null)
            return false;

        try
        {
            return keybind.IsBound && keybind.IsDown();
        }
        catch (System.NullReferenceException)
        {
            return false;
        }
    }

    // ----------------------------
    // 指定したキー設定がこのフレームで押されたかを判定する。
    // ----------------------------
    private bool IsKeybindPressed(KeybindList? keybind)
    {
        if (keybind is null)
            return false;

        try
        {
            return keybind.IsBound && keybind.JustPressed();
        }
        catch (System.NullReferenceException)
        {
            return false;
        }
    }
}
