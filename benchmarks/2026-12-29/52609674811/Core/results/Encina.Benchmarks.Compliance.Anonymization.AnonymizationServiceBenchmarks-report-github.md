```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,999.8 ns |  4,395.00 ns |   240.90 ns |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3391 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9,901.8 ns |  1,576.82 ns |    86.43 ns |  1.10 |    0.03 |    5 |  0.1678 | 0.0763 |    2872 B |        0.85 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,668.5 ns |    136.24 ns |     7.47 ns |  0.30 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,376.0 ns |    138.35 ns |     7.58 ns |  0.15 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,660.4 ns |  1,047.90 ns |    57.44 ns |  0.52 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     998.9 ns |     70.82 ns |     3.88 ns |  0.11 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 245,395.4 ns | 25,426.53 ns | 1,393.71 ns | 27.28 |    0.65 |    6 | 17.0898 | 0.4883 |  288512 B |       85.08 |
