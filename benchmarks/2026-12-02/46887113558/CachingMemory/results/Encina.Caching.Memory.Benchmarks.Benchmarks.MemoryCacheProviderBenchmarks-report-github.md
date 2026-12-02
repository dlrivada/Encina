```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.40 ns | 4.521 ns | 0.248 ns |  0.32 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.09 ns | 3.158 ns | 0.173 ns |  0.37 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 136.98 ns | 6.445 ns | 0.353 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 102.28 ns | 3.689 ns | 0.202 ns |  0.75 |      - |         - |        0.00 |
