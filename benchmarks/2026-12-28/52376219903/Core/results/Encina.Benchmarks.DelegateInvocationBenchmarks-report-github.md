```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.26 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     21.79 ns |     7.444 ns |   0.408 ns |     1.52 |    0.04 | 0.0010 |      - |      80 B |        1.00 |
| DirectCall              |     14.36 ns |     6.128 ns |   0.336 ns |     1.00 |    0.00 | 0.0009 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 25,572.08 ns | 3,149.904 ns | 172.657 ns | 1,781.54 |   37.28 | 0.0610 | 0.0305 |    5287 B |       66.09 |
| GenericTypeConstruction |     89.35 ns |     9.327 ns |   0.511 ns |     6.22 |    0.13 | 0.0017 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     60.20 ns |    20.774 ns |   1.139 ns |     4.19 |    0.11 | 0.0017 |      - |     144 B |        1.80 |
