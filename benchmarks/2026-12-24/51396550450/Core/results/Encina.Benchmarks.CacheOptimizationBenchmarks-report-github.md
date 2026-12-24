```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    46.409 ns |   5.2013 ns |  0.2851 ns |  0.87 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    16.184 ns |   4.2609 ns |  0.2336 ns |  0.30 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.344 ns |   0.0635 ns |  0.0035 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,617.837 ns | 267.8668 ns | 14.6827 ns | 49.00 |    0.29 | 0.0305 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    53.427 ns |   3.9464 ns |  0.2163 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,079.794 ns |  85.5825 ns |  4.6911 ns | 38.93 |    0.16 | 0.0229 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,681.512 ns |  78.7069 ns |  4.3142 ns | 50.19 |    0.19 | 0.0305 |    2680 B |          NA |
