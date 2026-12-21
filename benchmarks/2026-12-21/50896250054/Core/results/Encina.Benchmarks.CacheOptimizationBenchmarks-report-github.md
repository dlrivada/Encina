```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    29.093 ns |   3.3835 ns |  0.1855 ns |  0.81 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    10.786 ns |   1.3004 ns |  0.0713 ns |  0.30 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     1.067 ns |   0.4553 ns |  0.0250 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,168.512 ns | 384.0648 ns | 21.0519 ns | 60.25 |    1.08 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    36.000 ns |  12.1613 ns |  0.6666 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,624.355 ns | 406.7346 ns | 22.2945 ns | 45.13 |    0.90 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,143.069 ns | 273.3109 ns | 14.9811 ns | 59.54 |    1.01 | 0.1564 |    2680 B |          NA |
