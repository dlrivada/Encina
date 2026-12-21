```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    42.304 ns |   4.8814 ns |  0.2676 ns |  0.73 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    15.318 ns |   0.2318 ns |  0.0127 ns |  0.26 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.302 ns |   0.0099 ns |  0.0005 ns |  0.02 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,546.803 ns | 163.0017 ns |  8.9347 ns | 61.17 |    0.32 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    57.984 ns |   5.7291 ns |  0.3140 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,780.845 ns | 856.3662 ns | 46.9403 ns | 47.96 |    0.74 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,676.017 ns |  86.5756 ns |  4.7455 ns | 63.40 |    0.30 | 0.1564 |    2680 B |          NA |
