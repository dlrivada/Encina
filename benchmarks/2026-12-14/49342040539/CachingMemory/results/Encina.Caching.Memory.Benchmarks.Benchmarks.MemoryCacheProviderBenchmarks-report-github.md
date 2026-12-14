```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  34.95 ns | 6.196 ns | 0.340 ns |  0.34 |      - |         - |        0.00 |
| ExistsAsync_True   |  39.32 ns | 9.542 ns | 0.523 ns |  0.38 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 102.24 ns | 8.858 ns | 0.486 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  72.75 ns | 2.303 ns | 0.126 ns |  0.71 |      - |         - |        0.00 |
