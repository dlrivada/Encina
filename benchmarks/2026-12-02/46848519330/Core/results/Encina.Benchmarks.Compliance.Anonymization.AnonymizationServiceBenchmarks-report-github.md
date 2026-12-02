```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  10.012 μs | 3.4493 μs | 0.1891 μs |  1.00 |    0.00 |    5 |  0.2289 | 0.0916 |    4073 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  10.129 μs | 1.1454 μs | 0.0628 μs |  1.01 |    0.02 |    5 |  0.1984 | 0.0610 |    3544 B |        0.87 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.949 μs | 0.2980 μs | 0.0163 μs |  0.29 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.13 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.437 μs | 0.1370 μs | 0.0075 μs |  0.14 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.09 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   5.192 μs | 0.3516 μs | 0.0193 μs |  0.52 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.146 μs | 0.4228 μs | 0.0232 μs |  0.11 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 244.962 μs | 2.8527 μs | 0.1564 μs | 24.47 |    0.40 |    6 | 17.0898 | 0.4883 |  288512 B |       70.84 |
