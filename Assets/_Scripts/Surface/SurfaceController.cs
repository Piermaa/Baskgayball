using BaskgayBall.Core;
using UnityEngine;

namespace BaskgayBall.Stage
{
    public class SurfaceController : MonoBehaviour
    {
        [SerializeField] private SurfaceProfile[] profiles;
        [SerializeField] private Collider2D[] floorColliders;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [Tooltip("SpriteRenderer del fondo que cambiará con cada suelo (ej. FondoBasket_0).")]
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private SurfaceProfile currentProfile;

        public SurfaceProfile Current 
        { 
            get => currentProfile; 
            private set 
            { currentProfile = value; } 
        }

        private void Awake()
        {
            FindBackgroundRendererFallback();
        }

        private void FindBackgroundRendererFallback()
        {
            if (backgroundRenderer == null)
            {
                // Buscar por nombre habitual en la escena
                GameObject fondoObj = GameObject.Find("FondoBasket_0");
                if (fondoObj != null)
                {
                    backgroundRenderer = fondoObj.GetComponent<SpriteRenderer>();
                }
            }
        }

        public void Roll()
        {
            Current = BasketHelpers.GetRandomElement(profiles);

            if (Current == null) return;

            for (int i = 0; i < floorColliders.Length; i++)
            {
                if (floorColliders[i] != null)
                {
                    floorColliders[i].sharedMaterial = Current.Material;
                }
            }

            if (spriteRenderer != null)
            {
                Color tempColor = Current.GroundColor;
                tempColor.a = 0.1f;
                spriteRenderer.color = tempColor;
            }

            if (backgroundRenderer == null)
            {
                FindBackgroundRendererFallback();
            }

            if (backgroundRenderer != null && Current.BackgroundSprite != null)
            {
                backgroundRenderer.sprite = Current.BackgroundSprite;
            }
        }
    }
}
