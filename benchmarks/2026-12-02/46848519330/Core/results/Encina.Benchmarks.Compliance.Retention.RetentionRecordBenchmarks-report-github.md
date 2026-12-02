```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean       | Error     | StdDev   | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-----------:|----------:|---------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1,426.4 ns | 243.93 ns | 13.37 ns |  1.00 |    2 | 0.0114 | 0.0095 |    1088 B |        1.00 |
| &#39;Record: mark expired&#39;               |   902.2 ns | 161.89 ns |  8.87 ns |  0.63 |    1 | 0.0067 | 0.0057 |     624 B |        0.57 |
| &#39;Record: mark deleted (terminal)&#39;    |   886.2 ns | 167.13 ns |  9.16 ns |  0.62 |    1 | 0.0067 | 0.0057 |     624 B |        0.57 |
| &#39;Record: mark anonymized (terminal)&#39; |   861.6 ns |  31.07 ns |  1.70 ns |  0.60 |    1 | 0.0067 | 0.0057 |     624 B |        0.57 |
