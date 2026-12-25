```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                     | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,805.5 ns | 129.59 ns | 193.96 ns |  1.00 |    0.00 |    3 | 0.0057 | 0.0038 |     536 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   952.2 ns |  32.20 ns |  48.19 ns |  0.53 |    0.06 |    1 | 0.0038 | 0.0019 |     456 B |        0.85 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; | 1,324.0 ns |  42.32 ns |  62.04 ns |  0.74 |    0.09 |    2 | 0.0048 | 0.0038 |     440 B |        0.82 |
