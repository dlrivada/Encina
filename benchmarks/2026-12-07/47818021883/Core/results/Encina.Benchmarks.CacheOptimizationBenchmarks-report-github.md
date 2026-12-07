```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.05 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    34.0594 ns |   0.4524 ns |  0.0248 ns |  0.83 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    12.0111 ns |   0.2128 ns |  0.0117 ns |  0.29 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9365 ns |   0.0630 ns |  0.0035 ns |  0.02 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,251.9518 ns | 310.4727 ns | 17.0181 ns | 55.15 |    0.39 | 0.0305 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    40.8305 ns |   2.3538 ns |  0.1290 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,614.7478 ns | 134.7588 ns |  7.3866 ns | 39.55 |    0.19 | 0.0248 |    2224 B |          NA |
| Send_Query_CacheHit            | 2,327.0055 ns | 134.1708 ns |  7.3544 ns | 56.99 |    0.22 | 0.0305 |    2776 B |          NA |
