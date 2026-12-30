```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  52.78 ns | 2.282 ns | 0.125 ns |  0.28 |      - |         - |        0.00 |
| ExistsAsync_True   |  66.68 ns | 1.284 ns | 0.070 ns |  0.36 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 186.94 ns | 7.958 ns | 0.436 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 129.10 ns | 8.855 ns | 0.485 ns |  0.69 |      - |         - |        0.00 |
