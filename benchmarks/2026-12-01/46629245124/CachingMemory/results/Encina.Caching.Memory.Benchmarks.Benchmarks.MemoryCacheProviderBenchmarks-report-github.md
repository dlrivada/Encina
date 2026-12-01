```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  57.22 ns |  2.701 ns | 0.148 ns |  0.32 |      - |         - |        0.00 |
| ExistsAsync_True   |  65.78 ns |  1.149 ns | 0.063 ns |  0.37 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 176.09 ns | 14.052 ns | 0.770 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 129.65 ns | 24.597 ns | 1.348 ns |  0.74 |      - |         - |        0.00 |
