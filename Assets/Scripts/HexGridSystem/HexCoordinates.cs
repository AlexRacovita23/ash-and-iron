using UnityEngine;

[System.Serializable]
public struct HexCoordinates
{
    [SerializeField]
    private int q, r;

    public int Q => q;
    public int R => r;
    public int S => -q - r; // Cubic coordinates have q + r + s = 0

    public HexCoordinates(int q, int r)
    {
        this.q = q;
        this.r = r;
    }

    public override string ToString()
    {
        return $"({q},{r})";
    }

    // Two HexCoordinates are equal if they have the same q and r values
    public override bool Equals(object obj)
    {
        if (!(obj is HexCoordinates)) return false;
        HexCoordinates other = (HexCoordinates)obj;
        return q == other.q && r == other.r;
    }

    public override int GetHashCode()
    {
        return q * 31 + r;
    }

    // Static methods for coordinate conversion can be added here
}