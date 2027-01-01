# The third square has a function: a click on it changes its color.
from livechartscore import JsonChart


def on_pointer_down(e):
    square = e.visualElement.element
    square.fill = "#0f0" if square.fill == "#f00" else "#f00"


JsonChart({
    "visualElements": [
        {
            "type": "visual",
            "x": 100,
            "y": 100,
            "element": { "type": "rectangleGeometry", "width": 40, "height": 40, "fill": "#f00" }
        },
        {
            "type": "visual",
            "x": 5,
            "y": 5,
            "locationUnit": "chartValues",
            "element": { "type": "rectangleGeometry", "width": 40, "height": 40, "fill": "#f00" }
        },
        {
            "type": "visual",
            "id": "clickable",
            "pointerDown": "@on_pointer_down",
            "x": 150,
            "y": 100,
            "element": { "type": "rectangleGeometry", "width": 40, "height": 40, "fill": "#f00" }
        },
        {
            "type": "visual",
            "x": 200,
            "y": 100,
            "element": {
                "type": "variableSVGPathGeometry",
                "width": 40,
                "height": 40,
                "stroke": "#00f",
                "svgPath": "M11.0137 2.76683C11.379 1.89022 12.6208 1.89022 12.9861 2.76683L14.9102 7.38462C15.0654 7.75726 15.4295 8 15.8332 8H20.893C21.8234 8 22.2893 9.12483 21.6314 9.78268L17.5391 13.875C17.2823 14.1318 17.185 14.5076 17.2847 14.8568L18.9076 20.5369C19.1816 21.496 18.1122 22.2767 17.2822 21.7234L12.5546 18.5716C12.2187 18.3477 11.7811 18.3477 11.4452 18.5717L6.72544 21.7182C5.89284 22.2732 4.81988 21.49 5.09479 20.5279L6.71509 14.8568C6.81486 14.5076 6.71747 14.1318 6.46068 13.875L2.38859 9.8029C1.72328 9.13758 2.19448 8 3.13538 8H8.16658C8.57028 8 8.93438 7.75726 9.08965 7.38462L11.0137 2.76683Z"
            }
        },
        {
            "type": "visual",
            "x": 600,
            "y": 100,
            "element": { "type": "rectangleGeometry", "width": 40, "height": 40, "fill": "#000" }
        },
        {
            "type": "visual",
            "x": 250,
            "y": 100,
            "element": {
                "type": "variableSVGPathGeometry",
                "width": 40,
                "height": 40,
                "stroke": "#f00",
                "svgPath": "M0 20a20 20 0 1 0 40 0a20 20 0 1 0 -40 0Z M5 20a15 15 0 1 0 30 0a15 15 0 1 0 -30 0Z M10 20a10 10 0 1 0 20 0a10 10 0 1 0 -20 0Z"
            }
        },
        {
            "type": "visual",
            "x": 300,
            "y": 100,
            "element": {
                "type": "absoluteLayout",
                "width": 40,
                "height": 40,
                "children": [
                    { "type": "rectangleGeometry", "x": 0, "y": 0, "width": 40, "height": 40, "fill": "#808080" },
                    {
                        "type": "labelGeometry",
                        "x": 10,
                        "y": 10,
                        "text": "Hello",
                        "textSize": 10,
                        "horizontalAlign": "start",
                        "verticalAlign": "start",
                        "paint": "#000"
                    }
                ]
            }
        },
        {
            "type": "visual",
            "x": 350,
            "y": 100,
            "element": {
                "type": "stackLayout",
                "orientation": "vertical",
                "children": [
                    { "type": "circleGeometry", "width": 40, "height": 40, "fill": "#5F9EA0" },
                    { "type": "rectangleGeometry", "width": 40, "height": 40, "fill": "#00BFFF" },
                    { "type": "diamondGeometry", "width": 40, "height": 40, "fill": "#B0C4DE" }
                ]
            }
        },
        {
            "type": "visual",
            "x": 400,
            "y": 100,
            "element": {
                "type": "tableLayout",
                "cells": [
                    {
                        "row": 0,
                        "column": 0,
                        "content": {
                            "type": "labelGeometry",
                            "text": "A",
                            "textSize": 20,
                            "padding": 10,
                            "paint": "#000",
                            "verticalAlign": "start",
                            "horizontalAlign": "start"
                        }
                    },
                    {
                        "row": 0,
                        "column": 1,
                        "content": {
                            "type": "labelGeometry",
                            "text": "-",
                            "textSize": 20,
                            "padding": 10,
                            "paint": "#000",
                            "verticalAlign": "start",
                            "horizontalAlign": "start"
                        }
                    },
                    {
                        "row": 0,
                        "column": 2,
                        "content": {
                            "type": "labelGeometry",
                            "text": "B",
                            "textSize": 20,
                            "padding": 10,
                            "paint": "#000",
                            "verticalAlign": "start",
                            "horizontalAlign": "start"
                        }
                    },
                    {
                        "row": 1,
                        "column": 0,
                        "content": {
                            "type": "labelGeometry",
                            "text": "-",
                            "textSize": 20,
                            "padding": 10,
                            "paint": "#000",
                            "verticalAlign": "start",
                            "horizontalAlign": "start"
                        }
                    },
                    {
                        "row": 1,
                        "column": 1,
                        "content": {
                            "type": "labelGeometry",
                            "text": "C",
                            "textSize": 20,
                            "padding": 10,
                            "paint": "#000",
                            "verticalAlign": "start",
                            "horizontalAlign": "start"
                        }
                    },
                    {
                        "row": 1,
                        "column": 2,
                        "content": {
                            "type": "labelGeometry",
                            "text": "-",
                            "textSize": 20,
                            "padding": 10,
                            "paint": "#000",
                            "verticalAlign": "start",
                            "horizontalAlign": "start"
                        }
                    }
                ]
            }
        },
        {
            "type": "visual",
            "x": 500,
            "y": 100,
            "element": {
                "type": "container",
                "content": {
                    "type": "labelGeometry",
                    "text": "Hello",
                    "textSize": 20,
                    "padding": 10,
                    "paint": "#000",
                    "verticalAlign": "start",
                    "horizontalAlign": "start"
                },
                "geometry": { "stroke": { "type": "solid", "color": "#000", "strokeThickness": 3 }, "fill": "#D3D3D3" }
            }
        }
    ]
}, functions={"on_pointer_down": on_pointer_down})
