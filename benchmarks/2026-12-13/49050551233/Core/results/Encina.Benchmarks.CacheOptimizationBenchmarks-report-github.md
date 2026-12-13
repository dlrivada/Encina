```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean         | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    34.304 ns |  0.4085 ns |  0.5987 ns |  0.81 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    11.583 ns |  0.0612 ns |  0.0915 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.126 ns |  0.0009 ns |  0.0013 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,581.781 ns | 15.7621 ns | 22.0962 ns | 60.97 |    0.61 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    42.346 ns |  0.1665 ns |  0.2388 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,947.675 ns | 12.3973 ns | 17.7799 ns | 46.00 |    0.48 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,707.160 ns | 11.0212 ns | 16.1547 ns | 63.93 |    0.52 | 0.1564 |    2680 B |          NA |
