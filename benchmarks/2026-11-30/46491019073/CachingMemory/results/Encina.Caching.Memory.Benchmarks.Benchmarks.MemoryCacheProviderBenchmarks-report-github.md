```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.75 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.51 ns | 1.682 ns | 0.092 ns |  0.30 |      - |         - |        0.00 |
| ExistsAsync_True   |  49.66 ns | 3.203 ns | 0.176 ns |  0.34 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 146.12 ns | 2.056 ns | 0.113 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss |  93.41 ns | 1.475 ns | 0.081 ns |  0.64 |      - |         - |        0.00 |
