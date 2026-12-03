```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  53.23 ns |  1.212 ns | 0.066 ns |  0.29 |      - |         - |        0.00 |
| ExistsAsync_True   |  66.75 ns |  0.283 ns | 0.016 ns |  0.37 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 181.10 ns | 27.013 ns | 1.481 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 127.07 ns |  9.883 ns | 0.542 ns |  0.70 |      - |         - |        0.00 |
