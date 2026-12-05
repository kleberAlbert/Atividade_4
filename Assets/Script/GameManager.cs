using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("Tabuleiro 3x3")]
    [SerializeField] private PintePlataforma[] tiles = new PintePlataforma[9];

    [Header("Tanques e Combate - Jogador")]
    [SerializeField] private GameObject tankPrefab;
    [SerializeField] private Transform activeTank;
   // [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private float moveSpeed = 7f;
   // [SerializeField] private float projectileSpeed = 22f;

    [Header("Partículas de Combate")]
    [SerializeField] private ParticleSystem hitParticlePrefab;
    [SerializeField] private float attackEffectDuration = 0.35f;
    [SerializeField] private int playerDamage = 2;

    [Header("Tanques - Inimigo")]
    [SerializeField] private GameObject enemyTankPrefab;
    [SerializeField] private float enemyMoveSpeed = 7f;
    [SerializeField] private float delayBeforeEnemyTurn = 0.5f;

    [Header("Cenas")]
    [SerializeField] private string gameOverSceneName = "GameOver";

    private TileOwner[,] _board = new TileOwner[3, 3];
    private PintePlataforma _currentPlayerTile;
    private PintePlataforma _currentEnemyTile;
    private bool _isBusy;
    private bool _gameEnded;

    public static string LastMatchResult { get; private set; } = "Vitória!";

    private void Start()
    {
        _currentPlayerTile = null;
        _currentEnemyTile = null;
        _gameEnded = false;

        foreach (var tile in tiles)
        {
            if (tile != null)
            {
                tile.Initialize(this);
                tile.SetOwner(TileOwner.Neutral);
                _board[tile.row, tile.col] = TileOwner.Neutral;
            }
        }
    }

    public void RequestCaptureTile(PintePlataforma targetTile)
    {
        if (_isBusy || _gameEnded || targetTile == null) return;
        if (targetTile.CurrentOwner == TileOwner.Player) return;

        StartCoroutine(PlayerAndEnemyTurnRoutine(targetTile));
    }

    private IEnumerator PlayerAndEnemyTurnRoutine(PintePlataforma targetTile)
    {
        _isBusy = true;

        // Minha Vez
        if (targetTile.HasActiveDefender())
        {
            Transform turret = FindTurret(activeTank);
            Vector3 enemyPos = targetTile.defenderObject.transform.position;

            RotateTowards(turret != null ? turret : activeTank, enemyPos);
            yield return StartCoroutine(FireAtTarget(turret != null ? turret : activeTank, enemyPos));

            bool destroyed = targetTile.DamageDefender(playerDamage);
            if (!destroyed)
            {
                Debug.Log("O defensor ainda está ativo! HP restante: " + targetTile.defenderHp);
                _isBusy = false;
                yield break;
            }
            else
            {
                Debug.Log("O defensor foi destruído!");
            }
        }

        Transform movingTank = SpawnTank(_currentPlayerTile, activeTank, tankPrefab);
        Vector3 playerDest = GetTileDestination(targetTile, movingTank);
        yield return StartCoroutine(MoveTankTo(movingTank, playerDest, moveSpeed));

        activeTank = movingTank;
        _currentPlayerTile = targetTile;

        targetTile.SetOwner(TileOwner.Player);
        _board[targetTile.row, targetTile.col] = TileOwner.Player;

        if (CheckWinner(TileOwner.Player))
        {
            Debug.Log("Você venceu!");
            FinishGame("Vitória!");
            yield break;
        }

        if (IsBoardFull())
        {
            Debug.Log("Empate!");
            FinishGame("Empate!");
            yield break;
        }

        // --- Vez DO INIMIGO ---
        yield return new WaitForSeconds(delayBeforeEnemyTurn);

        PintePlataforma enemyChoice = ChooseEnemyTile();
        if (enemyChoice != null)
        {
            Transform enemyTank = SpawnTank(_currentEnemyTile, null, enemyTankPrefab);
            Vector3 enemyDest = GetTileDestination(enemyChoice, enemyTank);
            yield return StartCoroutine(MoveTankTo(enemyTank, enemyDest, enemyMoveSpeed));
        
            _currentEnemyTile = enemyChoice;
            enemyChoice.SetOwner(TileOwner.Enemy);
            _board[enemyChoice.row, enemyChoice.col] = TileOwner.Enemy;
        
            if (enemyTank != null)
            {
                enemyChoice.defenderObject = enemyTank.gameObject;
                enemyChoice.defenderHp = 2; 
                enemyChoice.defenderObject.SetActive(true);
            }
        
            if (CheckWinner(TileOwner.Enemy))
            {
                Debug.Log("Você perdeu!");
                FinishGame("Derrota!");
                yield break;
            }
        
            if (IsBoardFull())
            {
                Debug.Log("Empate! 2");
                FinishGame("Empate!");
                yield break;
            }
        }

        _isBusy = false;
    }

    private PintePlataforma ChooseEnemyTile()
    {
        // 1. Tenta completar 3 em linha para o inimigo
        PintePlataforma winningMove = FindWinningMove(TileOwner.Enemy);
        if (winningMove != null) return winningMove;

        // 2. Tenta bloquear 3 em linha do jogador
        PintePlataforma blockMove = FindWinningMove(TileOwner.Player);
        if (blockMove != null) return blockMove;

        // 3. Caso contrário, escolhe uma casa neutra aleatória
        List<PintePlataforma> neutralTiles = new List<PintePlataforma>();
        foreach (var tile in tiles)
        {
            if (tile != null && tile.CurrentOwner == TileOwner.Neutral)
            {
                neutralTiles.Add(tile);
            }
        }

        if (neutralTiles.Count == 0) return null;
        int index = Random.Range(0, neutralTiles.Count);
        return neutralTiles[index];
    }

    private PintePlataforma FindWinningMove(TileOwner candidateOwner)
    {
        foreach (var tile in tiles)
        {
            if (tile == null || tile.CurrentOwner != TileOwner.Neutral) continue;

            TileOwner backup = _board[tile.row, tile.col];
            _board[tile.row, tile.col] = candidateOwner;
            bool wins = CheckWinner(candidateOwner);
            _board[tile.row, tile.col] = backup;

            if (wins) return tile;
        }

        return null;
    }

    private bool IsBoardFull()
    {
        for (int r = 0; r < 3; r++)
        {
            for (int c = 0; c < 3; c++)
            {
                if (_board[r, c] == TileOwner.Neutral) return false;
            }
        }
        return true;
    }

    private void FinishGame(string result)
    {
        _gameEnded = true;
        _isBusy = false;
        LastMatchResult = result;
        SceneManager.LoadScene(gameOverSceneName);
    }

    private Transform SpawnTank(PintePlataforma originTile, Transform fallbackTank, GameObject prefab)
    {
        Vector3 spawnPos = originTile != null
            ? GetTileDestination(originTile, fallbackTank)
            : (fallbackTank != null ? fallbackTank.position : Vector3.zero);

        if (prefab != null)
        {
            GameObject created = Instantiate(prefab, spawnPos, Quaternion.identity);
            return created.transform;
        }

        if (fallbackTank != null)
        {
            fallbackTank.position = spawnPos;
        }
        return fallbackTank;
    }

    private Vector3 GetTileDestination(PintePlataforma tile, Transform tankRef)
    {
        float yPos = tankRef != null ? tankRef.position.y : 0f;
        if (tile.standPoint != null)
        {
            return new Vector3(tile.standPoint.position.x, yPos, tile.standPoint.position.z);
        }
        return new Vector3(tile.transform.position.x, yPos, tile.transform.position.z);
    }

    private Transform FindTurret(Transform tank)
    {
        if (tank == null) return null;
        return tank.Find("TankTurret.001");
    }

    private void RotateTowards(Transform obj, Vector3 worldTarget)
    {
        if (obj == null) return;
        Vector3 dir = worldTarget - obj.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            obj.rotation = Quaternion.LookRotation(dir);
        }
    }

   private IEnumerator FireAtTarget(Transform origin, Vector3 targetPos)
{
    if (hitParticlePrefab != null)
    {
        Vector3 spawnPos = new Vector3(targetPos.x, targetPos.y + 0.5f, targetPos.z);
        ParticleSystem effect = Instantiate(hitParticlePrefab, spawnPos, Quaternion.identity);
        effect.Play();

        float lifeTime = effect.main.duration + effect.main.startLifetime.constantMax;
        Destroy(effect.gameObject, Mathf.Max(lifeTime, attackEffectDuration));
    }

    yield return new WaitForSeconds(attackEffectDuration);
}

    private IEnumerator MoveTankTo(Transform tank, Vector3 destination, float speed)
    {
        if (tank == null) yield break;

        RotateTowards(tank, destination);

        while (Vector3.Distance(tank.position, destination) > 0.08f)
        {
            tank.position = Vector3.MoveTowards(
                tank.position,
                destination,
                speed * Time.deltaTime
            );
            yield return null;
        }

        tank.position = destination;
    }

    private bool CheckWinner(TileOwner owner)
    {
        for (int i = 0; i < 3; i++)
        {
            if (_board[i, 0] == owner && _board[i, 1] == owner && _board[i, 2] == owner) return true;
            if (_board[0, i] == owner && _board[1, i] == owner && _board[2, i] == owner) return true;
        }

        if (_board[0, 0] == owner && _board[1, 1] == owner && _board[2, 2] == owner) return true;
        if (_board[0, 2] == owner && _board[1, 1] == owner && _board[2, 0] == owner) return true;

        return false;
    }
}