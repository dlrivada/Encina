```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.32 ns | 3.446 ns | 0.189 ns |  0.32 |      - |         - |        0.00 |
| ExistsAsync_True   |  49.16 ns | 5.018 ns | 0.275 ns |  0.36 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 137.78 ns | 9.124 ns | 0.500 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss |  93.05 ns | 2.471 ns | 0.135 ns |  0.68 |      - |         - |        0.00 |
