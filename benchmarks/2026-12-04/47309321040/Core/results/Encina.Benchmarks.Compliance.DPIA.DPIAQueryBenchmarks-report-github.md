```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                               | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Get assessment by ID (cached)&#39;                      | 1,018.8 ns |   785.7 ns | 43.07 ns |  1.00 |    0.00 |    1 | 0.0038 | 0.0019 |     424 B |        1.00 |
| &#39;Get assessment by request type (pipeline hot-path)&#39; |   921.4 ns | 1,354.2 ns | 74.23 ns |  0.91 |    0.07 |    1 | 0.0038 | 0.0019 |     392 B |        0.92 |
| &#39;Get expired assessments&#39;                            |   997.2 ns |   416.9 ns | 22.85 ns |  0.98 |    0.04 |    1 | 0.0038 | 0.0029 |     400 B |        0.94 |
| &#39;Get all assessments&#39;                                |   967.6 ns |   314.1 ns | 17.22 ns |  0.95 |    0.04 |    1 | 0.0038 | 0.0029 |     400 B |        0.94 |
