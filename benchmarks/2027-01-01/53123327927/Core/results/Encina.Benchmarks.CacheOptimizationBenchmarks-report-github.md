```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    41.502 ns |  10.8595 ns |  0.5952 ns |  0.85 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    15.352 ns |   0.6742 ns |  0.0370 ns |  0.31 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.308 ns |   0.0803 ns |  0.0044 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,651.848 ns | 180.9914 ns |  9.9208 ns | 74.56 |    0.46 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    48.981 ns |   5.9795 ns |  0.3278 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,823.124 ns | 131.0032 ns |  7.1807 ns | 57.64 |    0.36 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,791.880 ns | 380.2073 ns | 20.8404 ns | 77.42 |    0.58 | 0.1526 |    2680 B |          NA |
