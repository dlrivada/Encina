```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean       | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-----------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1,691.5 ns | 254.88 ns | 13.97 ns |  1.00 |    0.00 |    2 | 0.0114 | 0.0095 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1,016.3 ns |  98.10 ns |  5.38 ns |  0.60 |    0.01 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark deleted (terminal)&#39;    |   963.3 ns | 294.43 ns | 16.14 ns |  0.57 |    0.01 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark anonymized (terminal)&#39; | 1,081.9 ns | 610.11 ns | 33.44 ns |  0.64 |    0.02 |    1 | 0.0067 | 0.0057 |     592 B |        0.56 |
