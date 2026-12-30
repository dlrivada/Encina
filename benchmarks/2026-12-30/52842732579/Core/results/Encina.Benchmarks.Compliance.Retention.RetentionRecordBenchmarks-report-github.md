```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.4 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 2.259 μs | 3.7075 μs | 0.2032 μs |  1.00 |    0.00 |    2 | 0.0114 | 0.0076 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.273 μs | 0.1390 μs | 0.0076 μs |  0.57 |    0.04 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.271 μs | 0.3490 μs | 0.0191 μs |  0.57 |    0.04 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.228 μs | 0.2323 μs | 0.0127 μs |  0.55 |    0.04 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
