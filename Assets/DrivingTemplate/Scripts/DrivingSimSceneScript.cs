using UnityEngine;

// fixme blade various playtest improve:
// Change the collider to work with the letters.
//  Increase driving speed
//  Add in the driving scenario text
//  Convey clearly that  you have points to spend in the pet game as a result of what you did in the driving game
//  Make the turn signal UI intuitive through art dept
//  Add Instructions for controls
// fixme connect data w/ pet game
public class DrivingSimSceneScript : MonoBehaviour
{
    // Route dashboard clicks through the scene's Input System EventSystem.
    private void Awake()
    {
        var cam = Camera.main;
        if (cam && !cam.TryGetComponent<UnityEngine.EventSystems.Physics2DRaycaster>(out _))
            cam.gameObject.AddComponent<UnityEngine.EventSystems.Physics2DRaycaster>();
    }

    public void ExitSimluationButtonOnClick()
    {
        Application.Quit();
    }
}
