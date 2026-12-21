```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.52 ns | 2.865 ns | 0.157 ns |  0.28 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.63 ns | 9.064 ns | 0.497 ns |  0.33 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 158.26 ns | 1.909 ns | 0.105 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 100.60 ns | 8.027 ns | 0.440 ns |  0.64 |      - |         - |        0.00 |
