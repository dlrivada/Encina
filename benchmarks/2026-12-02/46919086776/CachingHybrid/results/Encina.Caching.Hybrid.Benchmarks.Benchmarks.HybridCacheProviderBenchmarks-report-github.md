```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.71 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|---------:|--------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |   878.5 ns | 43.60 ns | 2.39 ns |  0.83 | 0.0067 |     624 B |        1.24 |
| ExistsAsync_True   |   907.3 ns | 99.08 ns | 5.43 ns |  0.85 | 0.0067 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,063.6 ns | 48.53 ns | 2.66 ns |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss |   882.8 ns | 77.29 ns | 4.24 ns |  0.83 | 0.0067 |     624 B |        1.24 |
