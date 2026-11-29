```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.12GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                     | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,351.9 ns | 52.22 ns | 76.54 ns |  1.00 |    0.08 |    2 | 0.0324 | 0.0305 |     600 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   713.1 ns | 26.66 ns | 39.90 ns |  0.53 |    0.04 |    1 | 0.0248 | 0.0238 |     440 B |        0.73 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   691.2 ns | 22.01 ns | 32.26 ns |  0.51 |    0.04 |    1 | 0.0248 | 0.0238 |     440 B |        0.73 |
