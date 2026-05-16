using UnityEngine;
using Utils;

namespace UI
{
    public class TempPop : MonoBehaviour
    {
        private void OnEnable()
        {
            BlurToggle.SetBlur(true);
        }

        private void OnDisable()
        {
            BlurToggle.SetBlur(false);
        }
    }
}