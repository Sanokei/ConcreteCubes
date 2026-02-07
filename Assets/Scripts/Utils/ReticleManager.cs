using UnityEngine;
using DG.Tweening;
using Shapes2D;

public class ReticleManager : MonoBehaviour
{
    [SerializeField] Camera _PlayerCamera;
    [SerializeField] RectTransform _ReticleTransform;
    [SerializeField] Shape _Reticle;
    // Reticle size variables
    [SerializeField] float _StartingSize = 15f;
    [SerializeField] float _InteractionSize = 30f;
    // Inner cutout size (for thickness control) - as percentage (0-1)
    [SerializeField] [Range(0f, 0.9f)] float _StartingInnerCutout = 0.4f;
    [SerializeField] [Range(0f, 0.9f)] float _InteractionInnerCutout = 0.6f;
    // Outline size
    [SerializeField] float _StartingOutlineSize = 10f;
    [SerializeField] float _InteractionOutlineSize = 8f;
    // Speed
    [SerializeField] float _SizeChangeSpeed = 0.2f; // lower is faster
    [SerializeField] float _ReachDistance = 6f;

    // Flag
    bool _IsInOriginalState = true;
    void Start()
    {
        // Set reticle to starting size
        _ReticleTransform.sizeDelta = new Vector2(_StartingSize, _StartingSize);
        _Reticle.settings.correctScaling = true;
        _Reticle.settings.outlineSize = _StartingOutlineSize;
        
        // Set up inner cutout for thickness control
        SetReticleInnerCutout(_StartingInnerCutout);
    }
    void Update()
    {
        //send out raycast
        RaycastHit hit;
        // instead of the raycast being for 
        if (Physics.Raycast(_PlayerCamera.transform.position, _PlayerCamera.transform.forward, out hit, Mathf.Infinity))
        {
            // test if the hit object is a certain number of units away
            //if raycast hits an interactable object
            if (hit.collider.CompareTag("Interactable") && _IsInOriginalState && Vector3.Distance(_PlayerCamera.transform.position, hit.collider.transform.position) <= _ReachDistance)
            {
                _IsInOriginalState = false;
                // increase reticle size
                DOVirtual.Float(_StartingSize, _InteractionSize, _SizeChangeSpeed, value => _ReticleTransform.sizeDelta = new Vector2(value, value));
                DOVirtual.Float(_StartingOutlineSize, _InteractionOutlineSize, _SizeChangeSpeed, value => _Reticle.settings.outlineSize = value);
                DOVirtual.Float(_StartingInnerCutout, _InteractionInnerCutout, _SizeChangeSpeed, value => SetReticleInnerCutout(value));
            }
            else if (!_IsInOriginalState && (!hit.collider.CompareTag("Interactable") || Vector3.Distance(_PlayerCamera.transform.position, hit.collider.transform.position) > _ReachDistance))
            {
                // decrease reticle size
                DOVirtual.Float(_InteractionSize, _StartingSize, _SizeChangeSpeed, value => _ReticleTransform.sizeDelta = new Vector2(value, value));
                DOVirtual.Float(_InteractionOutlineSize, _StartingOutlineSize, _SizeChangeSpeed, value => _Reticle.settings.outlineSize = value);
                DOVirtual.Float(_InteractionInnerCutout, _StartingInnerCutout, _SizeChangeSpeed, value => SetReticleInnerCutout(value));
                _IsInOriginalState = true;
            }
        }
        else if (!_IsInOriginalState)
        {
            // decrease reticle size
            DOVirtual.Float(_InteractionSize, _StartingSize, _SizeChangeSpeed, value => _ReticleTransform.sizeDelta = new Vector2(value, value));
            DOVirtual.Float(_InteractionOutlineSize, _StartingOutlineSize, _SizeChangeSpeed, value => _Reticle.settings.outlineSize = value);
            DOVirtual.Float(_InteractionInnerCutout, _StartingInnerCutout, _SizeChangeSpeed, value => SetReticleInnerCutout(value));
            _IsInOriginalState = true;
        }
    }

    /// <summary>
    /// Sets the inner cutout size to control reticle thickness
    /// </summary>
    /// <param name="innerCutoutPercentage">Size of the inner cutout as percentage (0-1, higher = thicker ring/smaller hole)</param>
    private void SetReticleInnerCutout(float innerCutoutPercentage)
    {
        // For Shapes2D Ellipse, we use innerCutout which is a percentage of the radii
        if (_Reticle.settings.shapeType == Shapes2D.ShapeType.Ellipse)
        {
            // Directly use the percentage value (already 0-1 range)
            float cutoutPercent = Mathf.Clamp01(innerCutoutPercentage);
            _Reticle.settings.innerCutout = new Vector2(cutoutPercent, cutoutPercent);
        }
        else
        {
            Debug.LogWarning("Inner cutout functionality works best with Ellipse shape type. " +
                           "Please change the Shape component to Ellipse type in the inspector.");
        }
    }

    // Coroutine to set reticle Size
}