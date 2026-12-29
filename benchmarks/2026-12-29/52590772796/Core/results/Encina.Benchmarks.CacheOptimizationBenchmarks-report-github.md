```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    42.937 ns |   5.0235 ns |  0.2754 ns |  0.87 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    15.448 ns |   3.5914 ns |  0.1969 ns |  0.31 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.306 ns |   0.0633 ns |  0.0035 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,720.333 ns | 468.4768 ns | 25.6788 ns | 75.65 |    0.59 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    49.177 ns |   5.2739 ns |  0.2891 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,750.009 ns |  86.1463 ns |  4.7220 ns | 55.92 |    0.30 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,761.632 ns | 245.5560 ns | 13.4598 ns | 76.49 |    0.46 | 0.1564 |    2680 B |          NA |
