```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    45.647 ns |   4.5445 ns |  0.2491 ns |  0.83 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    18.209 ns |   1.6740 ns |  0.0918 ns |  0.33 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.397 ns |   0.0542 ns |  0.0030 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,701.717 ns | 165.9292 ns |  9.0951 ns | 48.88 |    0.19 | 0.0305 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    55.274 ns |   2.8794 ns |  0.1578 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,182.832 ns | 108.7705 ns |  5.9621 ns | 39.49 |    0.14 | 0.0229 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,760.865 ns | 239.2839 ns | 13.1160 ns | 49.95 |    0.24 | 0.0305 |    2680 B |          NA |
