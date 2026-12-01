```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    41.597 ns |   1.1069 ns |  0.0607 ns |  0.83 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    13.640 ns |   0.3186 ns |  0.0175 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.952 ns |   1.2762 ns |  0.0700 ns |  0.04 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,818.446 ns |  81.3788 ns |  4.4606 ns | 76.49 |    0.38 | 0.1106 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    49.924 ns |   5.1157 ns |  0.2804 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,782.846 ns |  91.1101 ns |  4.9941 ns | 55.74 |    0.28 | 0.0877 |    2224 B |          NA |
| Send_Query_CacheHit            | 3,990.761 ns | 321.4074 ns | 17.6174 ns | 79.94 |    0.49 | 0.1068 |    2776 B |          NA |
