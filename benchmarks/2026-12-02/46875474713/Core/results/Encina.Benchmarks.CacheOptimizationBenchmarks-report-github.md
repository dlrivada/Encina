```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.06 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.7400 ns |   0.7390 ns | 0.0405 ns |  0.83 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    11.9994 ns |   0.2042 ns | 0.0112 ns |  0.29 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9350 ns |   0.0688 ns | 0.0038 ns |  0.02 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,333.8798 ns | 154.6193 ns | 8.4752 ns | 57.08 |    0.24 | 0.0305 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    40.8877 ns |   2.3835 ns | 0.1306 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,653.6392 ns |  14.5426 ns | 0.7971 ns | 40.44 |    0.11 | 0.0248 |    2224 B |          NA |
| Send_Query_CacheHit            | 2,402.7967 ns | 117.9187 ns | 6.4635 ns | 58.77 |    0.21 | 0.0305 |    2776 B |          NA |
