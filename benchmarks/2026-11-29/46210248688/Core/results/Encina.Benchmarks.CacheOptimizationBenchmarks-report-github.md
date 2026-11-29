```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean          | Error      | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|-----------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    31.0543 ns |  0.0572 ns |  0.0839 ns |  0.956 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    10.3785 ns |  0.0197 ns |  0.0289 ns |  0.319 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.2062 ns |  0.0063 ns |  0.0092 ns |  0.006 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,573.6628 ns |  4.7459 ns |  6.6530 ns | 79.200 |    0.28 | 0.0305 |    2856 B |          NA |
| Cache_GetOrAdd_Direct          |    32.4958 ns |  0.0544 ns |  0.0798 ns |  1.000 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,106.6557 ns |  9.1638 ns | 13.1425 ns | 64.829 |    0.43 | 0.0229 |    2232 B |          NA |
| Send_Query_CacheHit            | 2,717.4929 ns | 13.5326 ns | 20.2549 ns | 83.627 |    0.65 | 0.0305 |    2832 B |          NA |
