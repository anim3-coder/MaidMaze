using UnityEngine;

public class TutorialFinishTrigger : MonoBehaviour
{
    private bool _finished;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_finished) return;

        if (other.GetComponentInParent<Body>() != null)
        {
            _finished = true;
            if (NetGame.singleton != null)
                NetGame.singleton.StopHost();
        }
    }
}