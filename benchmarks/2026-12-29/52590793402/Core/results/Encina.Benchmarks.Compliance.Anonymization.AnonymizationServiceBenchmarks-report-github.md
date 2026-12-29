```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,012.2 ns |  4,548.61 ns |   249.32 ns |  1.00 |    0.00 |    5 |  0.1526 | 0.0763 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,386.9 ns |  3,134.81 ns |   171.83 ns |  1.05 |    0.03 |    5 |  0.1678 | 0.0763 |    2872 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,698.2 ns |    733.91 ns |    40.23 ns |  0.34 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,367.0 ns |     97.22 ns |     5.33 ns |  0.17 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,640.8 ns |    538.80 ns |    29.53 ns |  0.58 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     970.4 ns |     72.23 ns |     3.96 ns |  0.12 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 241,112.0 ns | 28,170.09 ns | 1,544.10 ns | 30.11 |    0.84 |    6 | 17.0898 | 0.4883 |  288512 B |      103.04 |
