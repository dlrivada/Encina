```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    34.542 ns |   8.6228 ns |  0.4726 ns |  0.79 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    11.814 ns |   0.6495 ns |  0.0356 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.143 ns |   0.0230 ns |  0.0013 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,846.616 ns | 272.1841 ns | 14.9193 ns | 65.12 |    0.41 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    43.712 ns |   4.1135 ns |  0.2255 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,059.090 ns | 281.2950 ns | 15.4187 ns | 47.11 |    0.37 | 0.1297 |    2224 B |          NA |
| Send_Query_CacheHit            | 2,946.612 ns | 260.7596 ns | 14.2931 ns | 67.41 |    0.41 | 0.1640 |    2776 B |          NA |
