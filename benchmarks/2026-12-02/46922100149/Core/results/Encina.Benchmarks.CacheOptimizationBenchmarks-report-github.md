```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    43.888 ns |     3.1816 ns |  0.1744 ns |  0.85 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    15.221 ns |     3.4628 ns |  0.1898 ns |  0.29 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.303 ns |     0.0121 ns |  0.0007 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,916.987 ns | 1,414.3194 ns | 77.5236 ns | 75.86 |    1.34 | 0.1602 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    51.632 ns |     4.4966 ns |  0.2465 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,786.209 ns |   205.2933 ns | 11.2528 ns | 53.96 |    0.29 | 0.1297 |    2224 B |          NA |
| Send_Query_CacheHit            | 4,071.473 ns |   309.6934 ns | 16.9753 ns | 78.86 |    0.43 | 0.1602 |    2776 B |          NA |
