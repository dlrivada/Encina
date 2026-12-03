```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.96 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.36 ns | 3.059 ns | 0.168 ns |  0.33 |      - |         - |        0.00 |
| ExistsAsync_True   |  52.17 ns | 2.153 ns | 0.118 ns |  0.38 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 135.99 ns | 2.909 ns | 0.159 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 101.04 ns | 0.987 ns | 0.054 ns |  0.74 |      - |         - |        0.00 |
