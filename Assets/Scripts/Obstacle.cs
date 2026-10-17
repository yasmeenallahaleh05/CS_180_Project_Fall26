using UnityEngine;


public class Obstacle : MonoBehaviour
{
    [SerializeField] float speed = 2f;      // how fast it scrolls left
    [SerializeField] float destroyX = -12f; // x position where it is off-screen and removed

    void Update()
    {
        transform.Translate(Vector3.left * speed * Time.deltaTime);

        if (transform.position.x < destroyX)
        {
            Destroy(gameObject);
        }
    }
}