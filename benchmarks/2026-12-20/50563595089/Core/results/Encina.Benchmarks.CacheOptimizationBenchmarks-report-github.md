```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean         | Error      | StdDev     | Median       | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|-----------:|-----------:|-------------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    41.986 ns |  0.9316 ns |  1.3655 ns |    41.634 ns |  0.84 |    0.03 |      - |         - |          NA |
| TypeCheck_Cached               |    15.172 ns |  0.1202 ns |  0.1604 ns |    15.106 ns |  0.31 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.306 ns |  0.0035 ns |  0.0051 ns |     1.303 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,473.330 ns | 23.3334 ns | 32.7102 ns | 3,481.396 ns | 69.90 |    0.97 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    49.694 ns |  0.3460 ns |  0.5178 ns |    49.821 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,631.407 ns | 33.7637 ns | 50.5359 ns | 2,621.670 ns | 52.96 |    1.14 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,578.695 ns | 32.6707 ns | 47.8883 ns | 3,565.810 ns | 72.02 |    1.20 | 0.1564 |    2680 B |          NA |
