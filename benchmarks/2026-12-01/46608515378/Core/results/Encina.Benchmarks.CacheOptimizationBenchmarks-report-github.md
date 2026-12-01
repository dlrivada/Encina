```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error         | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|--------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    41.844 ns |     4.7358 ns |  0.2596 ns |   0.96 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    14.852 ns |     2.5609 ns |  0.1404 ns |   0.34 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.304 ns |     0.0200 ns |  0.0011 ns |   0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 4,472.065 ns |   253.0453 ns | 13.8703 ns | 102.67 |    0.50 | 0.1678 |    2856 B |          NA |
| Cache_GetOrAdd_Direct          |    43.558 ns |     3.7565 ns |  0.2059 ns |   1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 3,656.551 ns | 1,030.6101 ns | 56.4912 ns |  83.95 |    1.17 | 0.1297 |    2232 B |          NA |
| Send_Query_CacheHit            | 4,738.559 ns |   318.3410 ns | 17.4493 ns | 108.79 |    0.56 | 0.1678 |    2832 B |          NA |
