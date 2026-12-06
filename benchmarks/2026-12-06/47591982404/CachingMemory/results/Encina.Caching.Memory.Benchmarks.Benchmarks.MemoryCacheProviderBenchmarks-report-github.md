```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.07 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  35.19 ns | 0.172 ns | 0.252 ns |  0.34 |      - |         - |        0.00 |
| ExistsAsync_True   |  39.72 ns | 0.361 ns | 0.541 ns |  0.39 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 102.70 ns | 0.656 ns | 0.920 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  73.87 ns | 0.634 ns | 0.868 ns |  0.72 |      - |         - |        0.00 |
