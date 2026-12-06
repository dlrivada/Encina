```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean         | Error      | StdDev     | Median       | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|-----------:|-----------:|-------------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    35.829 ns |  0.9730 ns |  1.4262 ns |    35.011 ns |  0.82 |    0.03 |      - |         - |          NA |
| TypeCheck_Cached               |    11.890 ns |  0.0879 ns |  0.1288 ns |    11.870 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.133 ns |  0.0061 ns |  0.0083 ns |     1.127 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,798.910 ns | 29.2700 ns | 42.9036 ns | 2,789.044 ns | 64.26 |    1.09 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    43.557 ns |  0.2387 ns |  0.3499 ns |    43.570 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,031.025 ns | 12.7252 ns | 17.8389 ns | 2,035.903 ns | 46.63 |    0.54 | 0.1297 |    2224 B |          NA |
| Send_Query_CacheHit            | 2,937.514 ns |  8.1261 ns | 11.3917 ns | 2,936.945 ns | 67.45 |    0.59 | 0.1640 |    2776 B |          NA |
