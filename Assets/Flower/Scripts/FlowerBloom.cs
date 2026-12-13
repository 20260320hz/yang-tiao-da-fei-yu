using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace Bloom
{
    public sealed class FlowerBloom : MonoBehaviour
    {
        public Transform head;
        public Transform[] petals;
        public Transform[] pollen;
        public Transform heart;
        private Quaternion[] opened;
        private Quaternion resting;
        private Vector3[] seeds;
        private float start;

        void Awake()
        {
            resting = head.localRotation;
            opened = System.Array.ConvertAll(petals, p => p.localRotation);
            seeds = System.Array.ConvertAll(pollen, p => p.localPosition);
            start = Time.time;
        }

        public void Replay() => start = Time.time;

        void Update()
        {
#if UNITY_EDITOR
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Replay();
#endif
            float t = Time.time - start;
            float ease = Mathf.SmoothStep(0,1,t/2.3f);
            head.localRotation = resting * Quaternion.Euler(2.5f*Mathf.Sin(t*1.3f), 4f*Mathf.Sin(t*.63f), 2f*Mathf.Sin(t*.82f));
            for (int i=0; i<petals.Length; ++i)
            {
                float layer = i < 10 ? 0 : i < 19 ? 1 : 2;
                float u = Mathf.Clamp01((t - layer*.28f - .10f*(1+Mathf.Sin(i*3.71f)))/1.9f);
                float a = Mathf.SmoothStep(0,1,u);
                float fold = (1-a)*(70-18*layer) + a*2.7f*Mathf.Sin(t*1.48f+i*.72f);
                petals[i].localRotation = opened[i]*Quaternion.Euler(-fold,0,0);
                petals[i].localScale = Vector3.one*Mathf.Lerp(.67f,1,a);
            }
            heart.localScale = Vector3.one * (.58f+.42f*ease);
            for(int i=0;i<pollen.Length;i++)
            {
                float p = Mathf.Repeat(t*(.095f+.014f*(i%5)) + i*.618034f,1);
                var offset = new Vector3(.022f*Mathf.Sin(6.28f*p+i), .39f*(p-.5f),.016f*Mathf.Cos(i+t));
                pollen[i].localPosition = seeds[i]+offset;
                pollen[i].localScale = Vector3.one*(ease*Mathf.Sin(Mathf.PI*p)*(.76f+.24f*Mathf.Sin(t*3+i)));
            }
        }
    }
}
