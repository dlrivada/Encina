```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    42.608 ns |  14.1457 ns |  0.7754 ns |   0.97 |    0.02 |      - |         - |          NA |
| TypeCheck_Cached               |    14.489 ns |   1.4820 ns |  0.0812 ns |   0.33 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.304 ns |   0.0207 ns |  0.0011 ns |   0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 4,634.704 ns | 296.0594 ns | 16.2280 ns | 105.84 |    1.27 | 0.1678 |    2856 B |          NA |
| Cache_GetOrAdd_Direct          |    43.794 ns |  10.7477 ns |  0.5891 ns |   1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 3,681.768 ns | 224.2359 ns | 12.2911 ns |  84.08 |    1.00 | 0.1297 |    2232 B |          NA |
| Send_Query_CacheHit            | 4,788.169 ns | 183.2461 ns | 10.0443 ns | 109.35 |    1.28 | 0.1678 |    2832 B |          NA |
