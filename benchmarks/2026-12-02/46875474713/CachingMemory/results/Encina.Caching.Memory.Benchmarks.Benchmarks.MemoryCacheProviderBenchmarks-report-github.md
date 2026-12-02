```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.78 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.52 ns | 1.028 ns | 0.056 ns |  0.31 |      - |         - |        0.00 |
| ExistsAsync_True   |  49.29 ns | 3.961 ns | 0.217 ns |  0.34 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 143.99 ns | 7.771 ns | 0.426 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss |  94.52 ns | 2.151 ns | 0.118 ns |  0.66 |      - |         - |        0.00 |
