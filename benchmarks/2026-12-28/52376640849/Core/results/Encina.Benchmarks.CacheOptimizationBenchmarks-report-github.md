```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    40.031 ns |   0.6407 ns |  0.0351 ns |  0.79 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    13.674 ns |   0.8009 ns |  0.0439 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.987 ns |   0.6051 ns |  0.0332 ns |  0.04 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,642.507 ns |  65.0565 ns |  3.5660 ns | 72.22 |    0.27 | 0.1068 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    50.434 ns |   3.8737 ns |  0.2123 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,820.087 ns | 518.4365 ns | 28.4173 ns | 55.92 |    0.53 | 0.0801 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,521.367 ns |  60.6722 ns |  3.3256 ns | 69.82 |    0.26 | 0.1030 |    2680 B |          NA |
