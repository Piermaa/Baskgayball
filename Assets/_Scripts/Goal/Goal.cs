using System.Collections.Generic;
using BaskgayBall.Input;
using UnityEngine;

namespace BaskgayBall.Goal
{
    public class Goal : MonoBehaviour, ISided
    {
        private const string PoleColliderObjectName = "Trunk";
        private const string PoleSpriteObjectName = "AroBasgayball_Abajo_0";
        private const string PlayerBoundaryObjectName = "PlayerBoundary";

        public EPlayerSide Side => ownerSide;
        public float CurrentHeightOffset { get; private set; }

        [SerializeField] private EPlayerSide ownerSide;
        [SerializeField] private bool facesRight;

        [Header("Height Adjustment")]
        [Tooltip("Elementos superiores del aro (tablero, aro, red, escudo, colisionadores superiores) que se desplazan verticalmente.")]
        [SerializeField] private Transform[] movableUpperParts;
        [Tooltip("Sprite del poste vertical cuya base permanece fija en el suelo.")]
        [SerializeField] private SpriteRenderer poleRenderer;
        [Tooltip("Collider del poste vertical cuya base permanece fija en el suelo.")]
        [SerializeField] private BoxCollider2D poleCollider;
        [Tooltip("Altura mínima permitida para el poste vertical al bajar el aro.")]
        [SerializeField, Min(0.1f)] private float minPoleHeight = 1f;

        private bool _initialized;
        private Vector3[] _initialUpperLocalPositions;

        private bool _hasPoleSprite;
        private Vector3 _initialPoleSpriteLocalPos;
        private Vector3 _initialPoleSpriteLocalScale;
        private float _poleSpriteLocalOffsetY;
        private float _initialPoleSpriteHeight;
        private float _initialPoleSpriteBottomY;

        private bool _hasPoleCollider;
        private Vector3 _initialPoleColliderLocalPos;
        private Vector3 _initialPoleColliderLocalScale;
        private float _poleColliderLocalOffsetY;
        private float _initialPoleColliderHeight;
        private float _initialPoleColliderBottomY;

        private void Awake()
        {
            BasketHelpers.ApplyFacing(transform, facesRight);
            EnsureInitialized();
        }

        public void SetHeightOffset(float worldHeightOffset)
        {
            EnsureInitialized();

            float scaleY = Mathf.Abs(transform.lossyScale.y);
            float localOffset = scaleY > 0.0001f ? worldHeightOffset / scaleY : worldHeightOffset;
            float clampedLocalOffset = ClampLocalOffset(localOffset);

            CurrentHeightOffset = scaleY > 0.0001f ? clampedLocalOffset * scaleY : clampedLocalOffset;

            if (movableUpperParts != null && _initialUpperLocalPositions != null)
            {
                int count = Mathf.Min(movableUpperParts.Length, _initialUpperLocalPositions.Length);
                for (int i = 0; i < count; i++)
                {
                    Transform part = movableUpperParts[i];
                    if (part == null) continue;

                    Vector3 initialPos = _initialUpperLocalPositions[i];
                    part.localPosition = new Vector3(initialPos.x, initialPos.y + clampedLocalOffset, initialPos.z);
                }
            }

            if (_hasPoleSprite && poleRenderer != null)
            {
                ApplyVerticalStretch(
                    poleRenderer.transform,
                    _initialPoleSpriteLocalPos,
                    _initialPoleSpriteLocalScale,
                    _poleSpriteLocalOffsetY,
                    _initialPoleSpriteHeight,
                    _initialPoleSpriteBottomY,
                    clampedLocalOffset);
            }

            if (_hasPoleCollider && poleCollider != null)
            {
                ApplyVerticalStretch(
                    poleCollider.transform,
                    _initialPoleColliderLocalPos,
                    _initialPoleColliderLocalScale,
                    _poleColliderLocalOffsetY,
                    _initialPoleColliderHeight,
                    _initialPoleColliderBottomY,
                    clampedLocalOffset);
            }

            Physics2D.SyncTransforms();
        }

        public void ResetHeight()
        {
            SetHeightOffset(0f);
        }

        private float ClampLocalOffset(float localOffset)
        {
            float minAllowedOffset = float.NegativeInfinity;

            if (_hasPoleSprite && _initialPoleSpriteHeight > 0.0001f)
            {
                minAllowedOffset = Mathf.Max(minAllowedOffset, minPoleHeight - _initialPoleSpriteHeight);
            }

            if (_hasPoleCollider && _initialPoleColliderHeight > 0.0001f)
            {
                minAllowedOffset = Mathf.Max(minAllowedOffset, minPoleHeight - _initialPoleColliderHeight);
            }

            return Mathf.Max(localOffset, minAllowedOffset);
        }

        private static void ApplyVerticalStretch(
            Transform target,
            Vector3 initialLocalPos,
            Vector3 initialLocalScale,
            float localGeometryOffsetY,
            float initialHeight,
            float initialBottomY,
            float heightDelta)
        {
            if (initialHeight <= 0.0001f) return;

            float newHeight = initialHeight + heightDelta;
            float scaleRatio = newHeight / initialHeight;
            float newScaleY = initialLocalScale.y * scaleRatio;
            float newCenterY = initialBottomY + newHeight * 0.5f;
            float newLocalPosY = newCenterY - localGeometryOffsetY * newScaleY;

            target.localScale = new Vector3(initialLocalScale.x, newScaleY, initialLocalScale.z);
            target.localPosition = new Vector3(initialLocalPos.x, newLocalPosY, initialLocalPos.z);
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            AutoPopulateMissingReferences();

            if (movableUpperParts != null)
            {
                _initialUpperLocalPositions = new Vector3[movableUpperParts.Length];
                for (int i = 0; i < movableUpperParts.Length; i++)
                {
                    if (movableUpperParts[i] != null)
                    {
                        _initialUpperLocalPositions[i] = movableUpperParts[i].localPosition;
                    }
                }
            }

            if (poleRenderer != null && poleRenderer.sprite != null)
            {
                Transform t = poleRenderer.transform;
                Bounds spriteBounds = poleRenderer.sprite.bounds;
                _initialPoleSpriteLocalPos = t.localPosition;
                _initialPoleSpriteLocalScale = t.localScale;
                _poleSpriteLocalOffsetY = spriteBounds.center.y;
                _initialPoleSpriteHeight = spriteBounds.size.y * Mathf.Abs(_initialPoleSpriteLocalScale.y);
                float initialCenterY = _initialPoleSpriteLocalPos.y + _poleSpriteLocalOffsetY * _initialPoleSpriteLocalScale.y;
                _initialPoleSpriteBottomY = initialCenterY - _initialPoleSpriteHeight * 0.5f;
                _hasPoleSprite = _initialPoleSpriteHeight > 0.0001f;
            }

            if (poleCollider != null)
            {
                Transform t = poleCollider.transform;
                _initialPoleColliderLocalPos = t.localPosition;
                _initialPoleColliderLocalScale = t.localScale;
                _poleColliderLocalOffsetY = poleCollider.offset.y;
                _initialPoleColliderHeight = poleCollider.size.y * Mathf.Abs(_initialPoleColliderLocalScale.y);
                float initialCenterY = _initialPoleColliderLocalPos.y + _poleColliderLocalOffsetY * _initialPoleColliderLocalScale.y;
                _initialPoleColliderBottomY = initialCenterY - _initialPoleColliderHeight * 0.5f;
                _hasPoleCollider = _initialPoleColliderHeight > 0.0001f;
            }
        }

        private void AutoPopulateMissingReferences()
        {
            if (poleCollider == null)
            {
                Transform trunk = transform.Find(PoleColliderObjectName);
                if (trunk != null)
                {
                    trunk.TryGetComponent(out poleCollider);
                }
            }

            if (poleRenderer == null)
            {
                Transform poleSprite = transform.Find(PoleSpriteObjectName);
                if (poleSprite != null)
                {
                    poleSprite.TryGetComponent(out poleRenderer);
                }
            }

            if (movableUpperParts == null || movableUpperParts.Length == 0)
            {
                var discovered = new List<Transform>();
                Transform poleColliderTransform = poleCollider != null ? poleCollider.transform : null;
                Transform poleSpriteTransform = poleRenderer != null ? poleRenderer.transform : null;

                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform child = transform.GetChild(i);
                    if (child == poleColliderTransform || child == poleSpriteTransform)
                    {
                        continue;
                    }

                    if (child.name == PlayerBoundaryObjectName ||
                        child.name == PoleColliderObjectName ||
                        child.name == PoleSpriteObjectName)
                    {
                        continue;
                    }

                    discovered.Add(child);
                }

                movableUpperParts = discovered.ToArray();
            }
        }

        private void OnDrawGizmosSelected()
        {
            BasketHelpers.ApplyFacing(transform, facesRight);
        }
    }
}
