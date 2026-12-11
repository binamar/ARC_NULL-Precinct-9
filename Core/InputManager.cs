using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace ArcNull.Core;

public sealed class InputManager
{
    private MouseState _previousMouse;
    private bool _wasTouching;
    private Vector2 _touchStartPos;
    private Vector2 _lastPointerPos;

    public Vector2 PointerPosition { get; private set; }
    public bool JustPressed { get; private set; }
    public bool JustTapped { get; private set; }
    public bool IsHeld { get; private set; }
    public float DragDeltaY { get; private set; }

    public void Update(ViewportScaler scaler)
    {
        JustPressed = false;
        JustTapped = false;
        DragDeltaY = 0f;

        TouchCollection touches = TouchPanel.GetState();
        if (touches.Count > 0)
        {
            TouchLocation primary = touches[0];
            Vector2 virtualPos = scaler.ScreenToVirtual(primary.Position);
            PointerPosition = virtualPos;

            if (primary.State == TouchLocationState.Pressed)
            {
                JustPressed = true;
                IsHeld = true;
                _wasTouching = true;
                _touchStartPos = virtualPos;
                _lastPointerPos = virtualPos;
            }
            else if (primary.State == TouchLocationState.Moved)
            {
                IsHeld = true;
                DragDeltaY = virtualPos.Y - _lastPointerPos.Y;
                _lastPointerPos = virtualPos;
            }
            else if (primary.State == TouchLocationState.Released)
            {
                IsHeld = false;
                if (_wasTouching && Vector2.Distance(virtualPos, _touchStartPos) < 42f)
                {
                    JustTapped = true;
                }
                _wasTouching = false;
            }
            return;
        }

        if (_wasTouching)
        {
            IsHeld = false;
            if (Vector2.Distance(PointerPosition, _touchStartPos) < 42f)
            {
                JustTapped = true;
            }
            _wasTouching = false;
        }

        // Mouse fallback for desktop/emulator testing
        MouseState mouse = Mouse.GetState();
        Vector2 mouseVirtual = scaler.ScreenToVirtual(new Vector2(mouse.X, mouse.Y));
        PointerPosition = mouseVirtual;

        bool leftDown = mouse.LeftButton == ButtonState.Pressed;
        bool prevLeftDown = _previousMouse.LeftButton == ButtonState.Pressed;

        if (leftDown && !prevLeftDown)
        {
            JustPressed = true;
            _touchStartPos = mouseVirtual;
            _lastPointerPos = mouseVirtual;
        }
        else if (leftDown && prevLeftDown)
        {
            DragDeltaY = mouseVirtual.Y - _lastPointerPos.Y;
            _lastPointerPos = mouseVirtual;
        }
        else if (!leftDown && prevLeftDown)
        {
            if (Vector2.Distance(mouseVirtual, _touchStartPos) < 42f)
            {
                JustTapped = true;
            }
        }

        IsHeld = leftDown;
        _previousMouse = mouse;
    }

    public bool TappedInside(Rectangle rect)
    {
        return JustTapped && rect.Contains((int)PointerPosition.X, (int)PointerPosition.Y);
    }

    public bool IsHovering(Rectangle rect)
    {
        return rect.Contains((int)PointerPosition.X, (int)PointerPosition.Y);
    }
}
