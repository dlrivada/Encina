```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean         | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.898 ns |  0.3672 ns |  0.5266 ns |  0.80 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    11.533 ns |  0.0319 ns |  0.0457 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.125 ns |  0.0006 ns |  0.0008 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,518.383 ns | 36.2841 ns | 54.3083 ns | 59.32 |    1.37 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    42.457 ns |  0.2679 ns |  0.3927 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,991.876 ns | 14.4509 ns | 21.1820 ns | 46.92 |    0.65 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,661.323 ns | 29.8609 ns | 40.8740 ns | 62.69 |    1.10 | 0.1564 |    2680 B |          NA |
