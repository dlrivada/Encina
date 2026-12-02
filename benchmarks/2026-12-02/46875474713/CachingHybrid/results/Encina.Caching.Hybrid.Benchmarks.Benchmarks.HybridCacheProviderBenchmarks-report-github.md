```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.74 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|---------:|--------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |   907.5 ns | 29.08 ns | 1.59 ns |  0.82 | 0.0067 |     624 B |        1.24 |
| ExistsAsync_True   |   933.0 ns | 40.82 ns | 2.24 ns |  0.84 | 0.0067 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,104.4 ns | 55.71 ns | 3.05 ns |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss |   911.3 ns | 31.57 ns | 1.73 ns |  0.83 | 0.0067 |     624 B |        1.24 |
