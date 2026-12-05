using UnityEngine;

public enum TileOwner
{
    Neutral = 0,
    Player = 1,
    Enemy = 2
}

[RequireComponent(typeof(MeshRenderer))]
public class PintePlataforma : MonoBehaviour
{
    public int row;
    public int col;

    [Header("Posição e Visual")]
    public Transform standPoint;
    [SerializeField] private Material neutralMaterial;
    [SerializeField] private Material playerMaterial;
    [SerializeField] private Material enemyMaterial;

    [Header("Alvo / Defensor (Opcional)")]
    public GameObject defenderObject;
    public int defenderHp = 2;

    private MeshRenderer _renderer;
    private GameManager _gameManager;

    public TileOwner CurrentOwner { get; private set; } = TileOwner.Neutral;

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        SetOwner(TileOwner.Neutral);
    }

    public void Initialize(GameManager manager)
    {
        _gameManager = manager;
        SetOwner(TileOwner.Neutral);
    }

    private void OnMouseDown()
    {
        if (_gameManager != null)
        {
            _gameManager.RequestCaptureTile(this);
        }
    }

    public bool HasActiveDefender()
    {
        return defenderObject != null && defenderObject.activeInHierarchy && defenderHp > 0;
    }

    public bool DamageDefender(int amount)
    {
        if (!HasActiveDefender()) return true;

        defenderHp -= amount;
        if (defenderHp <= 0)
        {
            defenderObject.SetActive(false);
            return true;
        }

        return false;
    }

    public void SetOwner(TileOwner newOwner)
    {
        CurrentOwner = newOwner;

        if (_renderer == null) return;

        _renderer.sharedMaterial = newOwner switch
        {
            TileOwner.Player => playerMaterial,
            TileOwner.Enemy => enemyMaterial,
            _ => neutralMaterial
        };
    }
}