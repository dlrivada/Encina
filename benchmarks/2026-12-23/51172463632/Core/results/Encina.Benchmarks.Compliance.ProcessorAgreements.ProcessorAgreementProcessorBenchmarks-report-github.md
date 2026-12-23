```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,685.2 ns | 2,723.67 ns | 149.29 ns |  1.00 |    0.00 |    2 | 0.0057 | 0.0038 |     504 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   964.6 ns | 1,074.04 ns |  58.87 ns |  0.58 |    0.06 |    1 | 0.0038 | 0.0019 |     424 B |        0.84 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; | 1,118.7 ns |    81.70 ns |   4.48 ns |  0.67 |    0.05 |    1 | 0.0048 | 0.0038 |     440 B |        0.87 |
