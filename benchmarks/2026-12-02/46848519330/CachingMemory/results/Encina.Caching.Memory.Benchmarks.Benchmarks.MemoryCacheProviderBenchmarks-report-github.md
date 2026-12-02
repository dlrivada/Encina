```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.69 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.57 ns | 1.566 ns | 0.086 ns |  0.31 |      - |         - |        0.00 |
| ExistsAsync_True   |  49.54 ns | 2.583 ns | 0.142 ns |  0.35 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 142.60 ns | 5.970 ns | 0.327 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss |  94.87 ns | 4.197 ns | 0.230 ns |  0.67 |      - |         - |        0.00 |
