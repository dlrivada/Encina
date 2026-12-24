```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    45.931 ns |   6.4945 ns | 0.3560 ns |  0.84 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    18.349 ns |   0.7677 ns | 0.0421 ns |  0.33 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.402 ns |   0.0628 ns | 0.0034 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,694.939 ns | 146.5474 ns | 8.0328 ns | 49.10 |    0.20 | 0.0305 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    54.889 ns |   3.6872 ns | 0.2021 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,087.224 ns |  49.0058 ns | 2.6862 ns | 38.03 |    0.13 | 0.0229 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,739.048 ns | 110.6558 ns | 6.0654 ns | 49.90 |    0.19 | 0.0305 |    2680 B |          NA |
