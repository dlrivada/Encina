```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1,705.6 ns | 1,764.4 ns | 96.71 ns |  1.00 |    0.00 |    2 | 0.0114 | 0.0095 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1,035.2 ns |   244.2 ns | 13.39 ns |  0.61 |    0.03 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark deleted (terminal)&#39;    | 1,047.8 ns |   966.9 ns | 53.00 ns |  0.62 |    0.04 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark anonymized (terminal)&#39; |   994.8 ns |   179.4 ns |  9.83 ns |  0.58 |    0.03 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
