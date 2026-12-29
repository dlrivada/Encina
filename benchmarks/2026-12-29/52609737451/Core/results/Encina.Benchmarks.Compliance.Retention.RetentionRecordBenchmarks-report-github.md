```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.32 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean       | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-----------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1,042.3 ns |  96.28 ns |  5.28 ns |  1.00 |    0.00 |    2 | 0.0629 | 0.0305 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               |   727.0 ns | 125.79 ns |  6.89 ns |  0.70 |    0.01 |    1 | 0.0343 | 0.0172 |     592 B |        0.56 |
| &#39;Record: mark deleted (terminal)&#39;    |   704.3 ns | 335.42 ns | 18.39 ns |  0.68 |    0.02 |    1 | 0.0343 | 0.0172 |     592 B |        0.56 |
| &#39;Record: mark anonymized (terminal)&#39; |   710.1 ns | 456.05 ns | 25.00 ns |  0.68 |    0.02 |    1 | 0.0343 | 0.0172 |     592 B |        0.56 |
