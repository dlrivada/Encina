```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,430.2 ns |  6,143.12 ns |   336.73 ns |  1.00 |    0.00 |    5 |  0.1526 | 0.0763 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,774.1 ns |  2,582.00 ns |   141.53 ns |  1.04 |    0.04 |    5 |  0.1831 | 0.0916 |    3469 B |        1.24 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,680.4 ns |    259.59 ns |    14.23 ns |  0.32 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,340.8 ns |    152.75 ns |     8.37 ns |  0.16 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,792.7 ns |     49.99 ns |     2.74 ns |  0.57 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     981.6 ns |     99.13 ns |     5.43 ns |  0.12 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 246,055.5 ns | 60,176.93 ns | 3,298.50 ns | 29.22 |    1.08 |    6 | 17.0898 | 0.4883 |  288512 B |      103.04 |
