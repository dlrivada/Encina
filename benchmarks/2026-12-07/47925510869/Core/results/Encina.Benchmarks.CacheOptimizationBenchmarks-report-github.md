```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    34.551 ns |  15.2372 ns |  0.8352 ns |  0.79 |    0.02 |      - |         - |          NA |
| TypeCheck_Cached               |    11.780 ns |   0.0478 ns |  0.0026 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.143 ns |   0.0188 ns |  0.0010 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,846.246 ns | 144.3690 ns |  7.9134 ns | 65.18 |    0.50 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    43.669 ns |   6.7223 ns |  0.3685 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,151.470 ns |  74.8095 ns |  4.1006 ns | 49.27 |    0.37 | 0.1297 |    2224 B |          NA |
| Send_Query_CacheHit            | 3,044.244 ns | 262.1794 ns | 14.3709 ns | 69.72 |    0.59 | 0.1640 |    2776 B |          NA |
