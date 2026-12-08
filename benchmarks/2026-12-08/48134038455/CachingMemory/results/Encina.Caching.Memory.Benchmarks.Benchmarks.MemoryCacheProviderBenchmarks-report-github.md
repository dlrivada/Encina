```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.6 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.56 ns |  2.437 ns | 0.134 ns |  0.33 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.14 ns |  1.835 ns | 0.101 ns |  0.38 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 136.26 ns | 10.173 ns | 0.558 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 105.61 ns |  6.046 ns | 0.331 ns |  0.78 |      - |         - |        0.00 |
