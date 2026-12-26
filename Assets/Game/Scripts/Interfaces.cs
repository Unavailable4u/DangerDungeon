// Anything the player's swing can hit.
public interface IHittable
{
    void Hit(int fromDirection);
}

// Anything that returns to its starting state after a death.
public interface IResettable
{
    void ResetState();
}
