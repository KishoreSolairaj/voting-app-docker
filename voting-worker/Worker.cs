using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using Npgsql;
using System;
using System.Threading;
using System.Threading.Tasks;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IDatabase _redisDb;
    private readonly string _postgresConn;

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;

        // Redis host from env or default
        string redisHost = Environment.GetEnvironmentVariable("REDIS_HOST") ?? "localhost:6379";
        var redis = ConnectionMultiplexer.Connect(redisHost);
        _redisDb = redis.GetDatabase();

        // PostgreSQL connection string from env or defaults
        string pgHost = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost";
        string pgUser = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "postgres";
        string pgPass = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? "postgres";
        string pgDb = Environment.GetEnvironmentVariable("POSTGRES_DB") ?? "voting";

        _postgresConn = $"Host={pgHost};Username={pgUser};Password={pgPass};Database={pgDb}";
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            // Fetch votes safely from Redis
            int dog = (int?)(await _redisDb.StringGetAsync("dog")) ?? 0;
            int cat = (int?)(await _redisDb.StringGetAsync("cat")) ?? 0;

            _logger.LogInformation($"[Worker] Dog={dog}, Cat={cat}");

            using var conn = new NpgsqlConnection(_postgresConn);
            await conn.OpenAsync(stoppingToken);

            string sql = @"
                INSERT INTO votes (item, count)
                VALUES (@item, @count)
                ON CONFLICT (item)
                DO UPDATE SET count = @count, updated_at = NOW();
            ";

            // Dog
            using (var cmd = new NpgsqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("item", "dog");
                cmd.Parameters.AddWithValue("count", dog);
                await cmd.ExecuteNonQueryAsync(stoppingToken);
            }

            // Cat
            using (var cmd = new NpgsqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("item", "cat");
                cmd.Parameters.AddWithValue("count", cat);
                await cmd.ExecuteNonQueryAsync(stoppingToken);
            }

            await Task.Delay(5000, stoppingToken);
        }
    }
}
