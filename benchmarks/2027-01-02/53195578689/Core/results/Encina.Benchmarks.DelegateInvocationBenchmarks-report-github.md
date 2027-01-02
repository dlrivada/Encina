```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.22 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     23.42 ns |     2.006 ns |   0.110 ns |     1.65 |    0.04 | 0.0010 |      - |      80 B |        1.00 |
| DirectCall              |     14.19 ns |     7.698 ns |   0.422 ns |     1.00 |    0.00 | 0.0009 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 25,915.22 ns | 7,366.941 ns | 403.807 ns | 1,827.83 |   52.46 | 0.0610 | 0.0305 |    5287 B |       66.09 |
| GenericTypeConstruction |     88.47 ns |    11.349 ns |   0.622 ns |     6.24 |    0.16 | 0.0017 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     59.06 ns |    16.335 ns |   0.895 ns |     4.17 |    0.12 | 0.0017 |      - |     144 B |        1.80 |
