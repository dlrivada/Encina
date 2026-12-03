```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  47.23 ns |  3.314 ns | 0.182 ns |  0.35 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.41 ns |  2.596 ns | 0.142 ns |  0.38 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 133.98 ns |  3.653 ns | 0.200 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 100.10 ns | 16.325 ns | 0.895 ns |  0.75 |      - |         - |        0.00 |
