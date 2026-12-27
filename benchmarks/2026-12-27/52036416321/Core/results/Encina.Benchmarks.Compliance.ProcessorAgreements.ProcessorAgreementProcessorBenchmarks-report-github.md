```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.93GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.74 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                     | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,836.6 ns | 117.05 ns | 175.19 ns |  1.00 |    0.00 |    2 | 0.0057 | 0.0038 |     536 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   977.7 ns |  28.02 ns |  41.94 ns |  0.54 |    0.06 |    1 | 0.0038 | 0.0019 |     456 B |        0.85 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   943.3 ns |  35.22 ns |  52.71 ns |  0.52 |    0.06 |    1 | 0.0038 | 0.0019 |     456 B |        0.85 |
