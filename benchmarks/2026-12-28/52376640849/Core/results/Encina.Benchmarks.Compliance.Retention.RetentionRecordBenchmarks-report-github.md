```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1,516.7 ns | 144.3 ns |  7.91 ns |  1.00 |    0.00 |    2 | 0.0114 | 0.0095 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               |   990.2 ns | 733.6 ns | 40.21 ns |  0.65 |    0.02 |    1 | 0.0067 | 0.0057 |     592 B |        0.56 |
| &#39;Record: mark deleted (terminal)&#39;    |   956.6 ns | 702.7 ns | 38.52 ns |  0.63 |    0.02 |    1 | 0.0067 | 0.0057 |     592 B |        0.56 |
| &#39;Record: mark anonymized (terminal)&#39; |   903.7 ns | 311.7 ns | 17.09 ns |  0.60 |    0.01 |    1 | 0.0067 | 0.0057 |     592 B |        0.56 |
