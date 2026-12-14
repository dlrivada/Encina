```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,856.1 ns |  4,347.67 ns |   238.31 ns |  1.00 |    0.00 |    5 |  0.1526 | 0.0763 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,468.4 ns |  5,822.99 ns |   319.18 ns |  0.96 |    0.04 |    5 |  0.1831 | 0.0916 |    3474 B |        1.24 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,684.8 ns |    208.47 ns |    11.43 ns |  0.30 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,346.6 ns |     61.02 ns |     3.34 ns |  0.15 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,661.6 ns |  1,206.10 ns |    66.11 ns |  0.53 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     970.1 ns |    127.21 ns |     6.97 ns |  0.11 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 242,115.1 ns | 63,041.78 ns | 3,455.53 ns | 27.35 |    0.72 |    6 | 17.0898 | 0.4883 |  288512 B |      103.04 |
