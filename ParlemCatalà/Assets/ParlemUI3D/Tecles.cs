using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace Parlem.UI3D
{
    static class Tecles
    {
#if ENABLE_INPUT_SYSTEM
        public static bool KeyDown(string id,bool hold=false)
        {
            var k=Keyboard.current;if(k==null)return false;
            Key key;if(!System.Enum.TryParse<Key>(id,true,out key))return false;
            return hold?k[key].isPressed:k[key].wasPressedThisFrame;
        }
        public static Vector2 Pos=>Mouse.current==null?Vector2.zero:Mouse.current.position.ReadValue();
        public static bool Click=>Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame;
        public static bool Drag=>Mouse.current!=null&&Mouse.current.rightButton.isPressed;
#else
        public static bool KeyDown(string id,bool hold=false)
        {
            KeyCode key;if(!System.Enum.TryParse<KeyCode>(id=="Enter"?"Return":id,true,out key))return false;
            return hold?Input.GetKey(key):Input.GetKeyDown(key);
        }
        public static Vector2 Pos=>Input.mousePosition;
        public static bool Click=>Input.GetMouseButtonDown(0);
        public static bool Drag=>Input.GetMouseButton(1);
#endif
    }
}
