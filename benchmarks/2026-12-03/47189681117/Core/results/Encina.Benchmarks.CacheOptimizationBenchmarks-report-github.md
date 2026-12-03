```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    40.248 ns |   1.1314 ns |  0.0620 ns |  0.79 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    14.295 ns |   0.3653 ns |  0.0200 ns |  0.28 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.845 ns |   3.4107 ns |  0.1870 ns |  0.04 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,787.672 ns | 204.6348 ns | 11.2167 ns | 74.25 |    0.37 | 0.1106 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    51.014 ns |   4.6192 ns |  0.2532 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,745.717 ns | 222.4079 ns | 12.1909 ns | 53.82 |    0.31 | 0.0877 |    2224 B |          NA |
| Send_Query_CacheHit            | 3,992.564 ns | 591.5836 ns | 32.4267 ns | 78.27 |    0.64 | 0.1068 |    2776 B |          NA |
