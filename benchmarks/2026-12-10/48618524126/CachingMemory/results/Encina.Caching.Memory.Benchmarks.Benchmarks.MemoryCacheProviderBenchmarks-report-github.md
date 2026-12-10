```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.32 ns |  0.328 ns | 0.018 ns |  0.33 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.67 ns |  2.673 ns | 0.147 ns |  0.38 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 136.17 ns |  3.956 ns | 0.217 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 102.11 ns | 26.447 ns | 1.450 ns |  0.75 |      - |         - |        0.00 |
