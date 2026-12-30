```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.71GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    44.625 ns |  28.9353 ns |  1.5860 ns |  0.90 |    0.03 |      - |         - |          NA |
| TypeCheck_Cached               |    15.380 ns |   1.8955 ns |  0.1039 ns |  0.31 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.303 ns |   0.0158 ns |  0.0009 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,489.872 ns | 257.3795 ns | 14.1078 ns | 70.61 |    0.38 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    49.426 ns |   4.1709 ns |  0.2286 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,683.070 ns | 121.6686 ns |  6.6691 ns | 54.28 |    0.25 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,616.947 ns | 317.0464 ns | 17.3784 ns | 73.18 |    0.42 | 0.1564 |    2680 B |          NA |
