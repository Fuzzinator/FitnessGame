using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Handles the positioning of optimal strike points for jabs and directional strikes.
/// Currently marked as potentially obsolete but retained for backward compatibility or future use.
/// </summary>
public class OptimalStrikePositioning : MonoBehaviour
{
    /// <summary>
    /// The transform representing the optimal position for jab strikes.
    /// </summary>
    [SerializeField]
    private Transform _optimalJabStrikePoint;

    /// <summary>
    /// The transform representing the optimal position for directional strikes.
    /// </summary>
    [SerializeField]
    private Transform _optimalDirectionalStrikePoint;

    /// <summary>
    /// Indicates whether the strike points have been initialized and set.
    /// </summary>
    private bool _setStrikePoints = false;

    /// <summary>
    /// Invoked whenever the optimal strike position is updated. The float parameter represents the updated arm length value.
    /// </summary>
    private UnityEvent<float> _onPositionChanged = new UnityEvent<float>();

    /// <summary>
    /// Public accessor for the position change event.
    /// </summary>
    public UnityEvent<float> OnPositionChanged => _onPositionChanged;

    /// <summary>
    /// Gets the current world position of the optimal jab strike point.
    /// Automatically initializes the strike points if they have not yet been set.
    /// </summary>
    public Vector3 JabStrikePoint
    {
        get
        {
            if (!_setStrikePoints)
            {
                GetAndSetStrikePoints();
            }
            return _optimalJabStrikePoint.position;
        }
    }

    /// <summary>
    /// Gets the current world position of the optimal directional strike point.
    /// Automatically initializes the strike points if they have not yet been set.
    /// </summary>
    public Vector3 DirectionalStrikePoint
    {
        get
        {
            if (!_setStrikePoints)
            {
                GetAndSetStrikePoints();
            }
            return _optimalDirectionalStrikePoint.position;
        }
    }

    /// <summary>
    /// Retrieves and initializes the optimal strike point positions using cached player arm length data.
    /// Also subscribes to changes in arm length settings to dynamically update strike points.
    /// </summary>
    private void GetAndSetStrikePoints()
    {
        var averageArmLength = SettingsManager.GetCachedFloat(SettingsManager.AverageArmLength, .75f);
        SettingsManager.TrySubscribeToCachedfloat(SettingsManager.AverageArmLength, SetStrikePoints);
    }

    /// <summary>
    /// Updates the positions of the jab and directional strike points based on the provided average arm length.
    /// </summary>
    /// <param name="averageArmLength">The average arm length value used to determine optimal strike distances.</param>
    private void SetStrikePoints(float averageArmLength)
    {
        if (_optimalDirectionalStrikePoint == null || _optimalJabStrikePoint == null)
        {
            return;
        }

        var strikePointPosition = _optimalDirectionalStrikePoint.position;

        // Set jab and directional strike points relative to arm length
        _optimalJabStrikePoint.position = new Vector3(strikePointPosition.x, strikePointPosition.y, averageArmLength);
        _optimalDirectionalStrikePoint.position = new Vector3(strikePointPosition.x, strikePointPosition.y, averageArmLength * .85f);

        _setStrikePoints = true;
    }
}
